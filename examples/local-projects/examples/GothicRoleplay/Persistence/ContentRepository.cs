using Dapper;
using GothicRoleplay.Storage;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>SQL of the world content (content_entry and content_seed).</summary>
public sealed class ContentRepository(string connectionString)
{
    private const string Upsert =
        """
        INSERT INTO content_entry (path, section, id, shape, position, body)
        VALUES (@Path, @Section, @Id, @Shape, @Position, @Body::json)
        ON CONFLICT (path, section, id) DO UPDATE
        SET shape = excluded.shape, position = excluded.position, body = excluded.body, updated_at = now()
        """;
    private const string Delete = "DELETE FROM content_entry WHERE path = @Path AND section = @Section AND id = @Id";

    private sealed class EntryRow
    {
        public string Path { get; init; } = "";
        public string Section { get; init; } = "";
        public string Id { get; init; } = "";
        public string Shape { get; init; } = "";
        public int Position { get; init; }
        public string Body { get; init; } = "";

        public ContentEntry ToEntry() => new(new EntryKey(Path, Section, Id), Enum.Parse<EntryShape>(Shape, ignoreCase: true), Position, Body);
    }

    private sealed class SeedRow
    {
        public string Path { get; init; } = "";
        public string Section { get; init; } = "";
        public string Id { get; init; } = "";
        public string Hash { get; init; } = "";
    }

    public async Task<IReadOnlyList<string>> PrepareAsync()
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        return await MigrationRunner.ApplyAsync(connection).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ContentEntry>> LoadAsync()
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<EntryRow> rows = await connection.QueryAsync<EntryRow>(
            "SELECT path, section, id, shape, position, body::text AS Body FROM content_entry").ConfigureAwait(false);
        return [.. rows.Select(row => row.ToEntry())];
    }

    public async Task<IReadOnlyDictionary<EntryKey, string>> LoadSeedsAsync()
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<SeedRow> rows = await connection.QueryAsync<SeedRow>("SELECT path, section, id, hash FROM content_seed").ConfigureAwait(false);
        return rows.ToDictionary(row => new EntryKey(row.Path, row.Section, row.Id), row => row.Hash);
    }

    /// <summary>All or nothing. seeds: null leaves the memory about files unchanged.</summary>
    public async Task SaveAsync(IEnumerable<ContentEntry> written, IEnumerable<EntryKey> removed, IReadOnlyDictionary<EntryKey, string>? seeds = null)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(Delete, removed.Select(key => new { key.Path, key.Section, key.Id }).ToArray(), transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            Upsert,
            written.Select(entry => new
            {
                entry.Key.Path,
                entry.Key.Section,
                entry.Key.Id,
                Shape = entry.Shape.ToString().ToLowerInvariant(),
                entry.Position,
                entry.Body,
            }).ToArray(),
            transaction).ConfigureAwait(false);

        if (seeds is not null)
        {
            await connection.ExecuteAsync("DELETE FROM content_seed", transaction: transaction).ConfigureAwait(false);
            EntryKey[] keys = [.. seeds.Keys];
            await connection.ExecuteAsync(
                """
                INSERT INTO content_seed (path, section, id, hash)
                SELECT * FROM unnest(@Paths, @Sections, @Ids, @Hashes)
                """,
                new
                {
                    Paths = keys.Select(key => key.Path).ToArray(),
                    Sections = keys.Select(key => key.Section).ToArray(),
                    Ids = keys.Select(key => key.Id).ToArray(),
                    Hashes = keys.Select(key => seeds[key]).ToArray(),
                },
                transaction).ConfigureAwait(false);
        }

        await transaction.CommitAsync().ConfigureAwait(false);
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync().ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
