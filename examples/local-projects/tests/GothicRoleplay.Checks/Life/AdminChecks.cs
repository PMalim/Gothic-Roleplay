using System.Reflection;
using GothicOnline.Commands;
using GothicRoleplay;
using GothicRoleplay.Accounts;

/// <summary>Who may use the editor and the commands that change the world.</summary>
internal static class AdminChecks
{
    private static readonly string[] ForEverybody = ["attitude", "brotherhood", "dismount", "global", "ooc", "shout", "whisper"];

    public static void Run(Action<bool, string> check)
    {
        var home = new AdminList(null);
        check(home.IsOpen && home.Contains(null) && home.Contains("anybody"), "admins: without a list everybody");
        var list = new AdminList(" Anna, Jan ,");
        check(!list.IsOpen && list.Count == 2 && list.Contains("anna") && list.Contains("Jan"), "admins: logins in any case");
        check(!list.Contains("Ann") && !list.Contains(null) && !list.Contains(""), "admins: nobody else and nobody without an account");
        check(!new AdminList("").Contains("anna") && !new AdminList("").IsOpen, "admins: an empty list lets nobody in");
        check(new AdminList(" * ").IsOpen && new AdminList("*").Contains(null), "admins: an asterisk lets everybody in");
        string file = Path.GetTempFileName();
        File.WriteAllText(file, "# comment\nADMINS=Jan\n");
        check(AdminList.Load(file).Contains("jan") && !AdminList.Load(file).IsOpen, "admins: read from the file");
        File.WriteAllText(file, "Jan\n");
        check(!AdminList.Load(file).IsOpen && !AdminList.Load(file).Contains("Jan"), "admins: a broken file does not open the server");
        File.Delete(file);
        check(AdminList.Load(file).IsOpen, "admins: no file, no list");
        string[] open = [.. typeof(Gamemode)
            .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(method => method.GetCustomAttribute<CommandAttribute>())
            .OfType<CommandAttribute>()
            .Where(command => command.Permission != AdminList.Permission)
            .Select(command => command.Name)
            .Order(StringComparer.Ordinal)];
        check(open.SequenceEqual(ForEverybody), "admins: ordinary players have only harmless commands: " + string.Join(", ", open));
    }
}
