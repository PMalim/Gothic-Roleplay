namespace GothicRoleplay;

/// <summary>What one can do with another player after the left Ctrl: heal the unconscious, and in the guard fine and arrest.</summary>
public sealed partial class Gamemode
{
    private const double MeetRange = 500;

    private void StartMeetings()
    {
        server.Network.On<MeetRequestMessage>((player, message) => Meet(player, message.Player), RequestLimits);
        StartPlayerTrades();
    }

    private void Meet(Player player, int id)
    {
        Player? other = server.Players.FirstOrDefault(candidate => candidate.Id.Value == id);
        if (other is null || other.Id == player.Id || !CanWork(player, out _) || conversations.ContainsKey(player.Id))
        {
            return;
        }

        if (CanReach(player, other))
        {
            Open(player, new RescueWindow(this, player, other));
            return;
        }

        if (!AreClose(player, other))
        {
            Notify(player, Tr("Come closer."));
            return;
        }

        Open(player, new MeetWindow(this, player, other));
    }

    private static bool AreClose(Player one, Player other) =>
        other is { IsValid: true, IsSpawned: true, IsDead: false }
        && IsSameWorld(one.World.Value, other.World.Value)
        && one.Position.DistanceTo(other.Position).Centimeters <= MeetRange;
}
