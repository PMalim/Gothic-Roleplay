using GothicRoleplay.Accounts;

namespace GothicRoleplay;

/// <summary>Who may use the editor and the commands that change the world.</summary>
public sealed partial class Gamemode
{
    private readonly Dictionary<PlayerId, string> logins = [];
    private AdminList admins = new("");

    private void StartAdmins()
    {
        admins = AdminList.Load();
        server.Log(admins.IsOpen
            ? $"Administrators: everybody. Write logins to {AdminList.FileName} before the server becomes public."
            : $"Administrators: {admins.Count} accounts.");
        server.Commands.Permissions = (player, _) => IsAdmin(player);
        server.Events.PlayerDisconnected.Subscribe(e => logins.Remove(e.Player.Id));
    }

    private bool IsAdmin(Player player) => admins.Contains(logins.GetValueOrDefault(player.Id));
}
