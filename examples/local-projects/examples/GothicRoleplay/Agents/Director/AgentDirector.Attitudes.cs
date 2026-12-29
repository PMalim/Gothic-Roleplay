namespace GothicRoleplay.Agents;

/// <summary>What NPCs think of players: guild, reputation, own memories, fights, grudges and vendettas.</summary>
public sealed partial class AgentDirector
{
    private const string PlayerSide = "player";

    private Relation RelationOf(NpcAgent agent, string faction) =>
        Content.Settings.Factions.GetValueOrDefault(agent.Faction)?.GetValueOrDefault(faction, Relation.Neutral) ?? Relation.Neutral;

    public string GuildOf(string player) =>
        Guilds.TryGetValue(player, out string? guild) && Content.Settings.Guilds.ContainsKey(guild) ? guild : Content.Settings.DefaultGuild;

    /// <summary>The community of the faction; empty: none.</summary>
    public string CommunityOf(string faction) => Content.Settings.CommunityOf(faction);

    /// <summary>Who shares fights and grudges: the whole community, or the faction alone when it belongs to none.</summary>
    private string GroupOf(string faction) => CommunityOf(faction) is { Length: > 0 } community ? community : faction;

    public NpcIdentity IdentityOf(NpcAgent agent) =>
        new(agent.Key, agent.Name, agent.Spec.Label, CommunityOf(agent.Faction), agent.Faction);

    /// <summary>How the faction sees the player. Fights, grudges and vendettas come before the points.</summary>
    public Attitude AttitudeOf(string faction, string player) => AttitudeFrom(faction, player, ScoreOf(faction, player));

    /// <summary>How this very NPC sees the player: the opinion of the faction and what the two went through.</summary>
    public Attitude AttitudeOf(NpcAgent agent, string player) => AttitudeFrom(agent.Faction, player, ScoreOf(agent, player));

    public int ScoreOf(NpcAgent agent, string player) =>
        ScoreOf(agent.Faction, player) + (RelationsOf(player)?.AffinityOf(agent.Key) ?? 0);

    public int ScoreOf(string faction, string player) =>
        Content.Settings.Relations.PointsOf(FirstImpression(faction, player)) + (RelationsOf(player)?.ReputationIn(CommunityOf(faction)) ?? 0) + Support(player, CommunityOf(faction));

    /// <summary>How the community sees the player: as its worst disposed faction does.</summary>
    public Standing StandingIn(string community, string player)
    {
        Settings settings = Content.Settings;
        if (!settings.Communities.TryGetValue(community, out CommunityDef? definition) || definition.Factions.Count == 0)
        {
            return new Standing(0, Attitude.Neutral);
        }

        int score = definition.Factions.Min(faction => ScoreOf(faction, player));
        if (HasVendetta(definition.Factions[0], player))
        {
            score = Math.Min(score, settings.Relations.HostileAt);
        }

        return new Standing(Math.Clamp(score, -RelationRules.Limit, RelationRules.Limit), definition.Factions.Max(faction => AttitudeOf(faction, player)));
    }

    /// <summary>What the faction thinks of somebody it does not know yet: by the guild, otherwise as of any stranger.</summary>
    private Attitude FirstImpression(string faction, string player)
    {
        Settings settings = Content.Settings;
        if (settings.Guilds.GetValueOrDefault(GuildOf(player))?.Attitudes.TryGetValue(faction, out Attitude byGuild) is true)
        {
            return byGuild;
        }

        return TowardStrangers(faction) switch
        {
            Relation.Hostile => Attitude.Hostile,
            Relation.Friend => Attitude.Friend,
            _ => Attitude.Neutral,
        };
    }

    private Relation TowardStrangers(string faction) =>
        Content.Settings.Factions.GetValueOrDefault(faction)?.GetValueOrDefault(PlayerSide, Relation.Neutral) ?? Relation.Neutral;

    private Attitude AttitudeFrom(string faction, string player, int score)
    {
        Attitude usual = HasVendetta(faction, player) ? Attitude.Hostile : Content.Settings.Relations.AttitudeFor(score);
        return Social.Of(GroupOf(faction), player, now, usual);
    }

    /// <summary>Animals and monsters do not wait for a drawn weapon, and neither do communities that say so in the settings.</summary>
    private bool AttacksOnSight(string faction) =>
        !Content.Settings.Communities.TryGetValue(CommunityOf(faction), out CommunityDef? community) || community.AttackOnSight;

    /// <summary>What the player is to the senses of the NPC: an enemy to fight, or somebody to watch.</summary>
    private Relation RelationToward(NpcAgent agent, string player, out bool isFighting)
    {
        isFighting = Social.IsFighting(GroupOf(agent.Faction), player, now);
        if (isFighting)
        {
            return Relation.Hostile;
        }

        if (Hostility.IsEnemyOnSight(AttitudeOf(agent, player), AttacksOnSight(agent.Faction)))
        {
            return Relation.Hostile;
        }

        Relation relation = TowardStrangers(agent.Faction);
        return relation == Relation.Hostile ? Relation.Neutral : relation;
    }

    /// <summary>The player killed somebody of this community, and time does not heal that.</summary>
    public bool HasVendetta(string faction, string player) =>
        RelationsOf(player)?.HasVendetta(CommunityOf(faction)) ?? false;

    private void SwearVendetta(NpcAgent victim, Player murderer)
    {
        string community = CommunityOf(victim.Faction);
        // A summoned copy, e.g. a bandit of a raid, has nobody who would look for it.
        if (!Content.Settings.PermanentDeath || community.Length == 0 || victim.Spec.IsSummoned)
        {
            return;
        }

        fallen.Add(victim.Key);
        RelationsOf(SafeName(murderer))?.SwearVendetta(community);
        Log($"{SafeName(murderer)} killed {victim.Name} for good. Vendetta of '{community}'.");
        Murdered?.Invoke(victim, murderer);
    }

    /// <summary>Time left in game hours, for the database.</summary>
    public IReadOnlyDictionary<string, double> GrudgesOf(string player) =>
        Social.GrudgesOf(player, now).ToDictionary(grudge => grudge.Group, grudge => grudge.Left / dayLength * 24);

    /// <param name="hours">Community, or a faction outside all of them → game hours left.</param>
    public void RestoreGrudges(string player, IReadOnlyDictionary<string, double> hours)
    {
        foreach ((string group, double left) in hours)
        {
            Social.RestoreGrudge(GroupOf(group), player, now + GameHours(left));
        }
    }
}
