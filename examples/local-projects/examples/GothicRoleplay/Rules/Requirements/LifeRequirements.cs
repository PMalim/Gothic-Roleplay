namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: experience, fines, pay, health and property of the player (life.json).</summary>
internal static class LifeRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("level", RuleShape.Range, "the level of the player", "3", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => range.Contains(story.Level));
        }),
        new("points", RuleShape.Range, "learning points not used yet", "5", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => range.Contains(story.Points));
        }),
        new("fine", RuleShape.Ranges, "gold owed for crimes; a number alone: in the community of the speaker", "1", value => InCommunities(value, (story, community) => story.FineIn(community))),
        new("wage", RuleShape.Ranges, "gold earned with work and not paid yet; a number alone: in the community of the speaker", "1", value => InCommunities(value, (story, community) => story.WageIn(community))),
        new("ill", RuleShape.Flag, "has a wound or a fever", "true", value =>
        {
            bool expected = RuleJson.Flag(value);
            return new RequirementRule(story => story.IsIll == expected);
        }),
        new("rents", RuleShape.Names, "rents one of these rooms now (life.json, rooms)", "\"ROOM_LOBART_BARN\"", value =>
        {
            IReadOnlyList<string> rooms = RuleJson.Names(value);
            return new RequirementRule(story => rooms.Any(story.Rents), catalog => RuleCatalog.Demand(rooms, catalog.Rooms, Tr("room")));
        }),
        new("horse", RuleShape.Flag, "has a horse of their own", "false", value =>
        {
            bool expected = RuleJson.Flag(value);
            return new RequirementRule(story => story.HasHorse == expected);
        }),
        new("onPatrol", RuleShape.Flag, "is on a round of the guard now (the action 'patrol')", "false", value =>
        {
            bool expected = RuleJson.Flag(value);
            return new RequirementRule(story => story.IsOnPatrol == expected);
        }),
        new("pocket", RuleShape.Range, "the speaker has something to steal, and the chance in percent is within this range (life.json, pockets)", """{ "min": 60 }""", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => story.PocketChance >= 0 && range.Contains(story.PocketChance));
        }),
    ];

    private static RequirementRule InCommunities(System.Text.Json.JsonElement value, Func<IStoryView, string, int> read)
    {
        IReadOnlyDictionary<string, ValueRange> ranges = RuleJson.Ranges(value);
        return new RequirementRule(
            story => ranges.All(range => range.Value.Contains(read(story, range.Key))),
            catalog => RuleCatalog.Demand(ranges.Keys.Where(community => community.Length > 0), catalog.Communities, Tr("community")));
    }
}
