using System.Security.Cryptography;

namespace GothicRoleplay.Panel.Http;

/// <summary>
/// Settings of the panel from config/panel.env in the server folder. The file is made by itself, with a random password. The
/// environment variables PANEL_PASSWORD, PANEL_PORT, PANEL_BIND and PANEL_PROXY go first.
/// </summary>
public sealed record PanelSettings(string Password, int Port, bool IsPublic, bool IsBehindProxy)
{
    public const string FileName = "config/panel.env";
    public const int DefaultPort = 8090;
    public const int ShortestPassword = 10;
    private const string PasswordSigns = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Null: the panel is off and the reason is in the log.</summary>
    public static PanelSettings? Load(Action<string> log, string file = FileName)
    {
        Dictionary<string, string> values;
        try
        {
            CreateMissing(file, log);
            values = Read(file);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log($"Web panel is off: {file} was not read ({error.Message}).");
            return null;
        }

        foreach (string name in new[] { "PASSWORD", "PORT", "BIND", "PROXY" })
        {
            if (Environment.GetEnvironmentVariable("PANEL_" + name) is { Length: > 0 } value)
            {
                values[name] = value;
            }
        }

        string password = values.GetValueOrDefault("PASSWORD", "");
        if (password.Length < ShortestPassword)
        {
            log(password.Length == 0
                ? $"Web panel is off: empty PASSWORD in {file}."
                : $"Web panel is off: the password in {file} must have at least {ShortestPassword} characters.");
            return null;
        }

        int port = int.TryParse(values.GetValueOrDefault("PORT"), out int wanted) && wanted is > 0 and < 65536 ? wanted : DefaultPort;
        return new PanelSettings(
            password,
            port,
            values.GetValueOrDefault("BIND", "").Equals("all", StringComparison.OrdinalIgnoreCase),
            values.GetValueOrDefault("PROXY", "").Equals("true", StringComparison.OrdinalIgnoreCase));
    }

    private static void CreateMissing(string file, Action<string> log)
    {
        if (File.Exists(file) || Environment.GetEnvironmentVariable("PANEL_PASSWORD") is { Length: > 0 })
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        File.WriteAllText(file, $"""
            # Web panel of Gothic Roleplay (docs/panel.md).
            # PASSWORD: password of the page, at least {ShortestPassword} characters. Empty: the panel is off.
            PASSWORD={RandomNumberGenerator.GetString(PasswordSigns, 20)}
            PORT={DefaultPort}
            # BIND: localhost (this computer only) or all (from the network; read docs/panel.md first).
            BIND=localhost
            # PROXY: true when nginx with HTTPS stands in front of the panel on the same computer.
            PROXY=false

            """);
        log($"Web panel: a password was made in {file}.");
    }

    private static Dictionary<string, string> Read(string file)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in File.Exists(file) ? File.ReadLines(file) : [])
        {
            int equals = line.IndexOf('=');
            if (equals > 0 && !line.TrimStart().StartsWith('#'))
            {
                values[line[..equals].Trim()] = line[(equals + 1)..].Trim();
            }
        }

        return values;
    }
}
