using GothicRoleplay.Rules;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Guarded passages: a guard turns back whoever has no right to go in. Going out is free for everybody.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan GatePeriod = TimeSpan.FromMilliseconds(250);

    /// <summary>On which side of a gate the player was last seen.</summary>
    private readonly Dictionary<(PlayerId Player, string Gate), bool> gateSides = [];
    private TimeSpan gatesAt;

    private void StartGates()
    {
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed >= gatesAt)
            {
                gatesAt = e.Elapsed + GatePeriod;
                WatchGates();
            }
        });
        server.Events.PlayerDisconnected.Subscribe(e =>
        {
            foreach (var side in gateSides.Keys.Where(side => side.Player == e.Player.Id).ToArray())
            {
                gateSides.Remove(side);
            }
        });
    }

    private void WatchGates()
    {
        foreach (Player player in server.Players)
        {
            if (!player.IsSpawned
                || player.IsDead
                || !director.IsPlaying(player)
                || director.Editing.Contains(player.Id)
                || !IsSameWorld(player.World.Value, director.Content.Settings.World))
            {
                continue;
            }

            foreach ((string id, Gate gate) in LifeBook.Gates)
            {
                WatchGate(player, id, gate);
            }
        }
    }

    private void WatchGate(Player player, string id, Gate gate)
    {
        if (!gate.Covers(player.Position))
        {
            gateSides.Remove((player.Id, id));
            return;
        }

        bool isInside = gate.IsInside(player.Position);
        bool wasOutside = gateSides.TryGetValue((player.Id, id), out bool wasInside) && !wasInside;
        gateSides[(player.Id, id)] = isInside;
        if (isInside && wasOutside && GuardAt(gate) is { } guard && !MayPass(player, gate, guard))
        {
            TurnBack(player, id, gate, guard);
        }
    }

    private bool MayPass(Player player, Gate gate, NpcAgent guard) => StoryOf(player, guard) is not { } story || gate.Open.IsMet(story);

    private NpcAgent? GuardAt(Gate gate) => director.Agents
        .Where(agent => agent.IsAlive && !agent.IsAsleep && gate.Guards.Exists(guard => NpcKey.Matches(agent.Key, guard)))
        .Where(agent => agent.Position.DistanceTo(gate.Position).Centimeters <= Gate.GuardRadius)
        .MinBy(agent => agent.Position.DistanceTo(gate.Position).Centimeters);

    private void TurnBack(Player player, string id, Gate gate, NpcAgent guard)
    {
        if (rides.TryGetValue(player.Id, out Ride? ride))
        {
            Release(ride, false);
        }

        MoveTo(player, gate.Back);
        gateSides[(player.Id, id)] = false;
        director.Say(guard, gate.Stop, WitnessLine);
        if (gate.Hint.Length > 0)
        {
            Notify(player, gate.Hint);
        }
    }
}
