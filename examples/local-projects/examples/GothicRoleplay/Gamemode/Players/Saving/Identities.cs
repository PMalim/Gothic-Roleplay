using GothicOnline.Api;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private readonly Dictionary<PlayerId, string> identityKeys = [];
    private PlayerIdentity identity = null!;

    private void StartPeople()
    {
        string gamemode = Path.GetDirectoryName(contentDirectory)!;
        identity = PlayerIdentity.Load(Path.Combine(gamemode, "player-data", "identity.key"));

        server.Network.Register<PlayerIdentityMessage>();
        server.Events.PlayerDisconnected.Subscribe(e => identityKeys.Remove(e.Player.Id));

        if (server.IsHotReload)
        {
            foreach (Player player in server.Players)
            {
                Return(player);
            }
        }
    }

    /// <summary>A key from the G2O account and the nick: characters were called so before there were accounts.</summary>
    private string KeyFor(Player player) => identity.KeyFor(player.Uid.Length > 0 ? player.Uid : player.Serial, player.Name);

    /// <summary>Tells everybody who the player is. The character has to be in <c>characters</c> already.</summary>
    private void Introduce(Player player, string key)
    {
        identityKeys[player.Id] = key;
        SendIdentity(player, player.Id);

        foreach (Player other in server.Players)
        {
            if (other.Id == player.Id || !identityKeys.ContainsKey(other.Id))
            {
                continue;
            }

            SendIdentity(other, player.Id);
            SendMemory(other, player.Id);
            SendIdentity(player, other.Id);
        }
    }

    /// <summary>Tells everybody the new look of a player who is known already.</summary>
    private void ShowNewFace(Player player)
    {
        if (!identityKeys.ContainsKey(player.Id))
        {
            return;
        }

        foreach (Player other in server.Players)
        {
            if (identityKeys.ContainsKey(other.Id))
            {
                SendIdentity(other, player.Id);
            }
        }
    }

    private void SendIdentity(Player receiver, PlayerId about)
    {
        (string head, int face) = FaceOf(about);
        server.Network.Send(receiver, new PlayerIdentityMessage(about.Value, identityKeys[about], head, face));
    }

    /// <summary>An empty head means a body without a human face, e.g. after /instance.</summary>
    private (string Head, int Face) FaceOf(PlayerId id)
    {
        Player? player = server.Players.FirstOrDefault(player => player.Id == id);
        if (player is null || player.Instance != NpcInstance.Hero)
        {
            return ("", 0);
        }

        if (TryCharacter(player, out var character) && character.Look is { } look)
        {
            return (look.Head, look.Face);
        }

        PlayerVisual visual = player.Visual;
        return (visual.HeadModel, visual.HeadTxt);
    }
}
