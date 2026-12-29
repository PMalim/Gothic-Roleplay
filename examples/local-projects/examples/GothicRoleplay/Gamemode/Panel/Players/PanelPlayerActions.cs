using GothicRoleplay.Panel.Http;

namespace GothicRoleplay;

/// <summary>Panel: what an administrator can do to a player who is on the server.</summary>
public sealed partial class Gamemode
{
    private const int ReasonLength = 200;

    /// <returns>Null: it is a change of the character, not of the player in the world.</returns>
    private string? ActInWorld(Player player, PanelRequest request)
    {
        string act = request.DemandText("act");
        if (lobby.ContainsKey(player.Id) && act is not ("kick" or "message"))
        {
            throw new PanelException(Tr("This player is still choosing a character."));
        }

        return act switch
        {
            "kick" => KickPlayer(player, ReasonOf(request)),
            "message" => TellPlayer(player, PlainText.Clean(request.DemandText("text"), SpeechLength)),
            "teleport" => MovePlayer(player, PlaceIn(request)),
            "heal" => HealPlayer(player),
            "kill" => KillPlayer(player),
            _ => null,
        };
    }

    private static Position PlaceIn(PanelRequest request) => new(request.Real("x"), request.Real("y"), request.Real("z"));

    private static string TextOfMove(Position place) => Tr($"moved to {place.X:0}, {place.Y:0}, {place.Z:0}");

    private static string ReasonOf(PanelRequest request) => PlainText.Clean(request.Text("reason"), ReasonLength);

    private static string KickPlayer(Player player, string reason)
    {
        player.Kick(reason);
        return Tr($"kick ({(reason.Length > 0 ? reason : Tr("no reason"))})");
    }

    private static string TellPlayer(Player player, string text)
    {
        player.SendMessage(ColorRgb.Gold, Tr($"Administrator: {text}"));
        return Tr($"message: {text}");
    }

    private static void DemandAlive(Player player)
    {
        if (!player.IsSpawned || player.IsDead)
        {
            throw new PanelException(Tr("The character is unconscious or has not entered the game yet."));
        }
    }

    private static string MovePlayer(Player player, Position place)
    {
        DemandAlive(player);
        player.Position = place;
        return TextOfMove(place);
    }

    /// <summary>Also brings an unconscious player round.</summary>
    private string HealPlayer(Player player)
    {
        if (player is { IsSpawned: true, IsDead: true })
        {
            Raise(player, player.MaxHealth);
            return Tr("healing");
        }

        DemandAlive(player);
        player.Health = player.MaxHealth;
        return Tr("healing");
    }

    private static string KillPlayer(Player player)
    {
        DemandAlive(player);
        player.Health = 0;
        return Tr("kill");
    }
}
