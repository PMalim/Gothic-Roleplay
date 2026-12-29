using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Crimes: stealing from fields and beating people. Only what somebody of the community has seen counts.</summary>
public sealed partial class Gamemode
{
    private static readonly TimeSpan OneFight = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan WitnessLine = TimeSpan.FromSeconds(4);

    private readonly Dictionary<(PlayerId Player, NpcAgent Victim), TimeSpan> struckAt = [];
    private readonly Dictionary<(PlayerId Player, string Community), TimeSpan> attackedAt = [];

    private void StartCrimes()
    {
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (e.Attacker is Npc striker && e.Victim is Player victim && director.AgentOf(striker) is { } attacker)
            {
                attackedAt[(victim.Id, director.CommunityOf(attacker.Faction))] = server.Clock.Elapsed;
            }
            else if (e.Attacker is Player player && e.Victim is Npc struck && director.AgentOf(struck) is { } agent)
            {
                WatchStrike(player, agent);
            }
        });
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Killer is Player killer && e.Victim is Npc dead && director.AgentOf(dead) is { } victim)
            {
                WatchKill(killer, victim);
            }
            else if (e.Victim is Player beaten && e.Killer is Npc winner && director.AgentOf(winner) is { } guard)
            {
                Arrest(beaten, guard);
            }
        });
        server.Events.PlayerDisconnected.Subscribe(e =>
        {
            foreach (var strike in struckAt.Keys.Where(strike => strike.Player == e.Player.Id).ToArray())
            {
                struckAt.Remove(strike);
            }

            foreach (var attack in attackedAt.Keys.Where(attack => attack.Player == e.Player.Id).ToArray())
            {
                attackedAt.Remove(attack);
            }
        });
    }

    private bool HasLaw(string community) =>
        director.Content.Settings.Communities.TryGetValue(community, out CommunityDef? definition)
        && LifeBook.Rules.Crime.Kinds.Contains(definition.Kind, StringComparer.OrdinalIgnoreCase);

    private void WatchStrike(Player player, NpcAgent victim)
    {
        string community = director.CommunityOf(victim.Faction);
        TimeSpan now = server.Clock.Elapsed;
        bool isSameFight = struckAt.TryGetValue((player.Id, victim), out TimeSpan last) && now - last < OneFight;
        struckAt[(player.Id, victim)] = now;
        if (isSameFight || victim.Spec.Resident.IsBeast || !HasLaw(community) || IsDefending(player, community, now))
        {
            return;
        }

        Accuse(player, community, LifeBook.Rules.Crime.Hit, victim, Tr("Help! I am being beaten!"));
    }

    private void WatchKill(Player player, NpcAgent victim)
    {
        string community = director.CommunityOf(victim.Faction);
        if (!victim.Spec.Resident.IsBeast && HasLaw(community) && WitnessOf(community, player.Position, victim) is { } witness)
        {
            Accuse(player, community, LifeBook.Rules.Crime.Kill, witness, Tr("Murder! Murder!"));
        }
    }

    /// <summary>Whoever of the community struck first a moment ago cannot complain.</summary>
    private bool IsDefending(Player player, string community, TimeSpan now) =>
        attackedAt.TryGetValue((player.Id, community), out TimeSpan attacked) && now - attacked < OneFight;

    private NpcAgent? WitnessOf(string community, Position place, NpcAgent? except = null, double? radius = null) => director.Agents
        .Where(agent => agent != except && agent.IsAlive && !agent.IsAsleep && !agent.Spec.Resident.IsBeast)
        .Where(agent => director.CommunityOf(agent.Faction).Equals(community, StringComparison.OrdinalIgnoreCase))
        .Where(agent => agent.Position.DistanceTo(place).Centimeters <= (radius ?? LifeBook.Rules.Crime.WitnessRadius))
        .MinBy(agent => agent.Position.DistanceTo(place).Centimeters);

    private void WatchHarvest(Player player, ItemField field)
    {
        if (field.Owner.Length == 0 || !TryCharacter(player, out PlayerCharacter? character) || MayGather(character, field))
        {
            return;
        }

        if (WitnessOf(field.Owner, player.Position) is { } witness)
        {
            Accuse(player, field.Owner, LifeBook.Rules.Crime.Theft, witness, Tr("Hey! That is ours! Thief!"));
        }
    }

    /// <summary>Friends of the place and those it has sent to work.</summary>
    private bool MayGather(PlayerCharacter character, ItemField field) =>
        director.StandingIn(field.Owner, character.Nickname).Attitude == Attitude.Friend
        || ActiveMissions(character).Any(active => active.Mission.Needs.ContainsKey(field.Item));

    private void Accuse(Player player, string community, int fine, NpcAgent witness, string shout)
    {
        if (fine <= 0 || !TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        using var _ = causes.Begin("crime", witness.Key);
        PlayerLife life = LifeOf(character);
        life.AddFine(community, fine, DateTimeOffset.UtcNow);
        director.Say(witness, shout, WitnessLine);
        string place = director.Content.Settings.Communities[community].Label;
        Notify(player, Tr($"{witness.Name} has seen it. Your fine, {place}: {life.FineIn(community)} gold."));
        if (LeaderOf(community) is { IsAlive: true } leader)
        {
            Notify(player, Tr($"Fines are paid here to: {leader.Name}."));
        }
    }
}
