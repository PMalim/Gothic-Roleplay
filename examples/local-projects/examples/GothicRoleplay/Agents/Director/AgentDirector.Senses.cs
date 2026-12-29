namespace GothicRoleplay.Agents;

/// <summary>Senses: whom an NPC sees and what they are to it.</summary>
public sealed partial class AgentDirector
{
    private static readonly Dictionary<string, Relation> NoRelations = [];

    /// <summary>How far (cm) the fight has led it: from its post, or not at all while the fight it was called to stays in place.</summary>
    private float Strayed(NpcAgent agent, Character? chased, Position post)
    {
        float fromPost = post.DistanceTo(agent.Position).Centimeters;
        if (chased is not Player player || observers.GetValueOrDefault(player.Id) is not { } observer || GroundFor(agent, observer) is not { } place)
        {
            return fromPost;
        }

        return observer.Position.DistanceTo(place).Centimeters <= FightGround<NpcAgent>.Radius ? 0 : fromPost;
    }

    private void Sense(NpcAgent agent)
    {
        Settings settings = Content.Settings;
        IReadOnlyDictionary<string, Relation> relations = settings.Factions.GetValueOrDefault(agent.Faction) ?? NoRelations;
        float sight = (float)(agent.Spec.Resident.SightRadius ?? settings.SightRadius);
        Position here = agent.Position;
        Character? enemy = null, danger = null, threat = null, prey = null, friend = null, player = null, attacker = null;
        float enemyD = float.MaxValue, dangerD = float.MaxValue, threatD = float.MaxValue, preyD = float.MaxValue, friendD = float.MaxValue,
            playerD = float.MaxValue, attackerD = float.MaxValue;
        TimeSpan latestHit = TimeSpan.MinValue;
        PursuitRules chase = settings.Chase;
        bool fights = agent.Board.Has("enemy") || agent.Board.Has("attacker") || agent.Board.Has("prey");
        Position post = agent.Post.Update(agent.Task?.Position ?? agent.Spec.Home, here, fights, now, chase.Radius);

        if (agent.Attackers.Count > 0)
            foreach (var (character, _) in agent.Attackers.Where(pair => now - pair.Value > GrudgeTime || !pair.Key.IsValid).ToArray()) agent.Attackers.Remove(character);

        void Consider(Character other, Position at, Relation relation, float range, Position? fightAt = null)
        {
            float d = at.DistanceTo(here).Centimeters;
            if (d > range) return;
            bool hit = agent.Attackers.TryGetValue(other, out TimeSpan when);
            if ((hit || relation is Relation.Hostile or Relation.Hunt) && agent.Pursuit.IsLeaving(other, d, now, chase)) return;
            // Beyond the reach of a chase only somebody who hit it matters, or a fight it was called to.
            bool isCalled = fightAt is { } place && at.DistanceTo(place).Centimeters <= FightGround<NpcAgent>.Radius;
            if (!hit && !isCalled && relation is Relation.Hostile or Relation.Hunt && at.DistanceTo(post).Centimeters > chase.Radius) return;
            if (hit && when >= latestHit && d <= sight * 1.5f) { attacker = other; attackerD = d; latestHit = when; }
            if ((relation == Relation.Hostile || hit) && d < enemyD) { enemy = other; enemyD = d; }
            if (relation == Relation.Fear && d < dangerD) { danger = other; dangerD = d; }
            if ((relation is Relation.Hostile or Relation.Fear || hit) && d < threatD) { threat = other; threatD = d; }
            if (relation == Relation.Hunt && d < preyD) { prey = other; preyD = d; }
            if (relation == Relation.Friend && other is Npc && d < friendD) { friend = other; friendD = d; }
        }

        neighbours.Collect(here, sight + MovedSinceScan, nearby);
        foreach (NpcAgent other in nearby)
        {
            if (other == agent || !other.IsAlive || other.Position.DistanceTo(here).Centimeters > sight) continue;
            Consider(other.Npc!, other.Position, relations.GetValueOrDefault(other.Faction, Relation.Neutral), sight);
        }
        foreach (Observer observer in observers.Values)
        {
            if (!observer.Alive || Hidden(observer.Player)) continue;
            // Whoever attacked one of them is everybody's enemy, also out of sight (they run to the alarm).
            Relation relation = RelationToward(agent, observer.Name, out bool fight);
            float range = fight ? Math.Max(sight, (float)settings.AlarmRadius) : agent.IsAsleep ? SleeperRange : sight;
            Consider(observer.Player, observer.Position, relation, range, fight ? GroundFor(agent, observer) : null);
            float d = observer.Position.DistanceTo(here).Centimeters;
            if (d <= sight && d < playerD) { player = observer.Player; playerD = d; }
        }

        Character? chased = enemy ?? attacker ?? prey;
        float chasedD = enemy is not null ? enemyD : attacker is not null ? attackerD : preyD;
        if (agent.Pursuit.GivesUp(chased, chasedD, Strayed(agent, chased, post), now, chase))
        {
            // The next thought looks around again, without the one who got away.
            agent.Attackers.Remove(chased!);
            agent.Stuck.Clear();
            agent.Wake = true;
            enemy = enemy == chased ? null : enemy;
            threat = threat == chased ? null : threat;
            attacker = attacker == chased ? null : attacker;
            prey = prey == chased ? null : prey;
        }

        Blackboard board = agent.Board;
        void Write(string key, Character? value, float distance)
        {
            board.Set(key, value);
            if (value is null) board.Remove(key + ".distance");
            else board.Set(key + ".distance", Math.Round(distance));
        }
        Write("enemy", enemy, enemyD);
        Write("danger", danger, dangerD);
        Write("threat", threat, threatD);
        Write("prey", prey, preyD);
        Write("friend", friend, friendD);
        Write("player", player, playerD);
        Write("attacker", attacker, attackerD);
        Observer? seen = player is Player p ? observers.GetValueOrDefault(p.Id) : null;
        board.Set("player.armed", seen is { Armed: true });
        board.Set("player.attitude", seen is null ? null : AttitudeOf(agent, seen.Name).ToString().ToLowerInvariant());
        board.Set("player.guild", seen is null ? null : GuildOf(seen.Name));
    }
}
