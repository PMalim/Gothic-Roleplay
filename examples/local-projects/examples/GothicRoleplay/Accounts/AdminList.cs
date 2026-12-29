namespace GothicRoleplay.Accounts;

/// <summary>
/// Accounts that may use the F4 editor and the commands that change the world: ADMINS in config/admins.env (logins separated
/// with commas, * for everybody), or the environment variable GOTHIC_ADMINS. Without any of them everybody may, as on a server at home.
/// </summary>
public sealed class AdminList
{
    public const string FileName = "config/admins.env";
    public const string Variable = "GOTHIC_ADMINS";
    /// <summary>The permission of commands that are not for ordinary players.</summary>
    public const string Permission = "admin";

    private const string Everybody = "*";

    private readonly HashSet<string>? logins;

    /// <param name="logins">Null or *: everybody is an administrator. An empty text: nobody.</param>
    public AdminList(string? logins) =>
        this.logins = logins?.Trim() == Everybody ? null : logins?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public bool IsOpen => logins is null;

    public int Count => logins?.Count ?? 0;

    /// <param name="login">Null: somebody who has not signed in.</param>
    public bool Contains(string? login) => logins is null || (login is not null && logins.Contains(login));

    public static AdminList Load(string file = FileName)
    {
        if (Environment.GetEnvironmentVariable(Variable) is { } value)
        {
            return new AdminList(value);
        }

        if (!File.Exists(file))
        {
            return new AdminList(null);
        }

        string? line = File.ReadLines(file).Select(text => text.Trim()).FirstOrDefault(text => text.StartsWith("ADMINS=", StringComparison.OrdinalIgnoreCase));
        // A file without the entry is a mistake, and a mistake must not open the server to everybody.
        return new AdminList(line?["ADMINS=".Length..] ?? "");
    }
}
