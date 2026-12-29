using GothicRoleplay.Agents;
using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// Beasts that guard things hidden for a mission. Each player with the mission meets their own one. Others see it too,
/// because a fight has to look the same for everybody.
/// </summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan GuardPeriod = TimeSpan.FromSeconds(1);
    /// <summary>It appears before the player can see it and leaves when they are far away (cm).</summary>
    private const double GuardComes = 5000;
    private const double GuardLeaves = 8000;

    private readonly Dictionary<(PlayerId Player, string Find), NpcAgent> findGuards = [];
    private TimeSpan guardsAt;

    private void StartFindGuards()
    {
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (director.AgentOf(e.Victim) is { } victim)
            {
                RememberDeadGuard(victim);
            }
        });
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed >= guardsAt)
            {
                guardsAt = e.Elapsed + GuardPeriod;
                UpdateFindGuards(e.Elapsed);
            }
        });
    }

    private void RememberDeadGuard(NpcAgent victim)
    {
        foreach ((PlayerId Player, string Find) key in findGuards.Where(guard => guard.Value == victim).Select(guard => guard.Key).ToArray())
        {
            if (server.Players.FirstOrDefault(player => player.Id == key.Player) is not { } player
                || !TryCharacter(player, out PlayerCharacter? character)
                || FindsOf(character).FirstOrDefault(hidden => hidden.Id == key.Find) is not { } hidden)
            {
                continue;
            }

            character.Memory.Remember(MissionGoals.GuardFact(hidden.Mission, hidden.Index), 1, DateTimeOffset.UtcNow);
            SavePlayer(player, character);
        }
    }

    private void UpdateFindGuards(TimeSpan now)
    {
        foreach (((PlayerId Player, string Find) key, NpcAgent guard) in findGuards.ToArray())
        {
            if (!director.Agents.Contains(guard))
            {
                findGuards.Remove(key);
            }
            else if (guard.State == AgentState.Dead ? now - guard.DiedAt >= BeastPacks.BodyStays : !IsStillNeeded(key.Player, key.Find, guard))
            {
                director.Despawn(guard);
                findGuards.Remove(key);
            }
        }

        foreach (Player player in server.Players)
        {
            if (player.IsSpawned && !player.IsDead)
            {
                PlaceGuardsFor(player);
            }
        }
    }

    private bool IsStillNeeded(PlayerId id, string find, NpcAgent guard)
    {
        Player? player = server.Players.FirstOrDefault(player => player.Id == id);
        bool isNear = player is { IsSpawned: true } && Flat(player.Position, guard.Position) <= GuardLeaves;
        bool isOnMission = player is not null && TryCharacter(player, out PlayerCharacter? character) && FindsOf(character).Any(hidden => hidden.Id == find);
        return guard.InCombat || (isNear && isOnMission);
    }

    private void PlaceGuardsFor(Player player)
    {
        if (!IsSameWorld(player.World.Value, director.Content.Settings.World) || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        foreach (HiddenThing hidden in FindsFor(player).ToArray())
        {
            if (hidden.Find.Guard is not { } guard
                || findGuards.ContainsKey((player.Id, hidden.Id))
                || Flat(player.Position, guard.Position) > GuardComes
                || character.Memory.Recall(MissionGoals.GuardFact(hidden.Mission, hidden.Index)) > 0
                || director.Content.Khorinis.Find(guard.Who) is not { } kind)
            {
                continue;
            }

            NpcAgent born = director.Summon(kind, guard.Position);
            born.StaysDead = true;
            findGuards[(player.Id, hidden.Id)] = born;
        }
    }
}
