namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: relations with the speaker, other characters and groups.</summary>
internal static class RelationRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("attitude", RuleShape.Names, "the attitude of the speaker is one of: friend, neutral, cold", """["friend", "neutral"]""", value =>
        {
            HashSet<Attitude> attitudes = [.. RuleJson.Names(value).Select(RuleJson.Choice<Attitude>)];
            return new RequirementRule(story => attitudes.Contains(story.Attitude));
        }),
        new("score", RuleShape.Ranges, "score of the relation with the speaker (a number) or with other characters: guild + reputation + affinity", "15", value =>
            People(value, (story, npc) => story.ScoreOf(npc))),
        new("affinity", RuleShape.Ranges, "affinity of the speaker (a number) or of other characters", """{ "bau_950_lobart": 20 }""", value =>
            People(value, (story, npc) => story.AffinityOf(npc))),
        new("reputation", RuleShape.Ranges, "reputation in the speaker's group (a number) or in others", """{ "FAC_KHORINIS": 30 }""", value =>
        {
            IReadOnlyDictionary<string, ValueRange> ranges = RuleJson.Ranges(value);
            return new RequirementRule(
                story => ranges.All(range => range.Value.Contains(story.ReputationIn(range.Key))),
                catalog => RuleCatalog.Demand(ranges.Keys.Where(name => name.Length > 0), catalog.Communities, Tr("communities")));
        }),
        new("guild", RuleShape.Names, "belongs to one of these guilds", """["GIL_MIL", "GIL_PAL"]""", value =>
        {
            IReadOnlyList<string> guilds = RuleJson.Names(value);
            return new RequirementRule(
                story => guilds.Contains(story.Guild, StringComparer.OrdinalIgnoreCase),
                catalog => RuleCatalog.Demand(guilds, catalog.Guilds, Tr("guild")));
        }),
        new("leader", RuleShape.Flag, "the speaker leads their community (settings.json, communities); when the leader is dead, everybody there counts as one", "true", value =>
        {
            bool expected = RuleJson.Flag(value);
            return new RequirementRule(story => story.IsLeader == expected);
        }),
        new("talks", RuleShape.Ranges, "so many talks with the speaker (a number) or with other characters (the next one counts after 10 min; the first meeting is better kept with 'remember')", """{ "max": 1 }""", value =>
            People(value, (story, npc) => story.TalksWith(npc))),
        new("dead", RuleShape.Names, "all these characters are dead", "\"bdt_1060_dexter\"", value =>
        {
            IReadOnlyList<string> npcs = RuleJson.Names(value);
            return new RequirementRule(story => npcs.All(story.IsDead), catalog => CheckNpcs(npcs, catalog));
        }),
        new("alive", RuleShape.Names, "all these characters are alive", "\"bau_950_lobart\"", value =>
        {
            IReadOnlyList<string> npcs = RuleJson.Names(value);
            return new RequirementRule(story => !npcs.Any(story.IsDead), catalog => CheckNpcs(npcs, catalog));
        }),
    ];

    /// <summary>A number is about the speaker and { "key": range } about other characters.</summary>
    private static RequirementRule People(System.Text.Json.JsonElement value, Func<IStoryView, string, int> read)
    {
        IReadOnlyDictionary<string, ValueRange> ranges = RuleJson.Ranges(value);
        return new RequirementRule(
            story => ranges.All(range => range.Value.Contains(read(story, range.Key))),
            catalog => CheckNpcs(ranges.Keys, catalog));
    }

    private static void CheckNpcs(IEnumerable<string> npcs, RuleCatalog catalog)
    {
        foreach (string npc in npcs)
        {
            catalog.DemandNpc(npc);
        }
    }
}
