using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>
/// The connection from config/postgres.env in the server folder; environment variables with the same names go first.
/// </summary>
public static class DatabaseSettings
{
    public const string DefaultFile = "config/postgres.env";

    private static readonly string[] Names =
        ["POSTGRES_HOST", "POSTGRES_PORT", "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD"];

    public static string? ConnectionString(string file = DefaultFile)
    {
        Dictionary<string, string> values = ReadFile(file);

        foreach (string name in Names)
        {
            if (Environment.GetEnvironmentVariable(name) is { Length: > 0 } value)
            {
                values[name] = value;
            }
        }

        if (!values.TryGetValue("POSTGRES_USER", out string? user) || !values.TryGetValue("POSTGRES_DB", out string? database))
        {
            return null;
        }

        return new NpgsqlConnectionStringBuilder
        {
            Host = values.GetValueOrDefault("POSTGRES_HOST", "127.0.0.1"),
            Port = int.Parse(values.GetValueOrDefault("POSTGRES_PORT", "5432")),
            Database = database,
            Username = user,
            Password = values.GetValueOrDefault("POSTGRES_PASSWORD", ""),
            Timeout = 5,
            CommandTimeout = 10,
            MaxPoolSize = 4,
            ApplicationName = "GothicRoleplay",
        }.ConnectionString;
    }

    private static Dictionary<string, string> ReadFile(string file)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(file))
        {
            return values;
        }

        foreach (string raw in File.ReadAllLines(file))
        {
            string line = raw.Trim();
            int equals = line.IndexOf('=');
            if (equals > 0 && !line.StartsWith('#'))
            {
                values[line[..equals].Trim()] = line[(equals + 1)..].Trim();
            }
        }

        return values;
    }
}
