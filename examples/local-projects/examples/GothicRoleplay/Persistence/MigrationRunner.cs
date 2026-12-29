using System.Reflection;
using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>
/// Runs Persistence/migrations/*.sql (built into the DLL) in the order of names, each once. A change of the schema is a new
/// file; applied ones must not be edited.
/// </summary>
public static class MigrationRunner
{
    private const string Folder = ".migrations.";
    private const long LockId = 0x476F7468; // two servers must not migrate one database at the same time

    public static IReadOnlyList<(string Name, string Sql)> All()
    {
        Assembly assembly = typeof(MigrationRunner).Assembly;
        var found = new List<(string, string)>();

        foreach (string resource in assembly.GetManifestResourceNames().Order(StringComparer.Ordinal))
        {
            int at = resource.IndexOf(Folder, StringComparison.Ordinal);
            if (at < 0 || !resource.EndsWith(".sql", StringComparison.Ordinal))
            {
                continue;
            }

            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
            found.Add((resource[(at + Folder.Length)..], reader.ReadToEnd()));
        }

        return found;
    }

    public static async Task<IReadOnlyList<string>> ApplyAsync(NpgsqlConnection connection)
    {
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("SELECT pg_advisory_xact_lock(@LockId)", new { LockId }, transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "CREATE TABLE IF NOT EXISTS schema_migration (name text PRIMARY KEY, applied_at timestamptz NOT NULL DEFAULT now())",
            transaction: transaction).ConfigureAwait(false);

        IEnumerable<string> known = await connection.QueryAsync<string>(
            "SELECT name FROM schema_migration",
            transaction: transaction).ConfigureAwait(false);
        HashSet<string> applied = [.. known];
        var done = new List<string>();

        foreach ((string name, string sql) in All())
        {
            if (applied.Contains(name))
            {
                continue;
            }

            await connection.ExecuteAsync(sql, transaction: transaction).ConfigureAwait(false);
            await connection.ExecuteAsync(
                "INSERT INTO schema_migration (name) VALUES (@name)",
                new { name },
                transaction).ConfigureAwait(false);
            done.Add(name);
        }

        await transaction.CommitAsync().ConfigureAwait(false);
        return done;
    }
}
