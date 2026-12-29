namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: the state of missions and facts remembered in conversations.</summary>
internal static class MissionRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        Mission("missionNew", "does not have this mission and has not finished it", state => state == MissionState.None),
        Mission("missionActive", "has this mission in progress (also when ready to be handed in)", state => state is MissionState.Active or MissionState.Ready),
        Mission("missionReady", "has done everything and can hand it in", state => state == MissionState.Ready),
        Mission("missionDone", "has finished this mission", state => state == MissionState.Done),
        new("missionAvailable", RuleShape.Names, "can take this mission now: for the first time, or again when it repeats", "\"MIS_LOBART_TURNIPS\"", value =>
        {
            IReadOnlyList<string> missions = RuleJson.Names(value);
            return new RequirementRule(
                story => missions.All(story.CanStart),
                catalog => RuleCatalog.Demand(missions, catalog.Missions, Tr("mission")));
        }),
        new("fact", RuleShape.Names, "all these facts have happened (action 'remember')", "\"FACT_KNOWS_PASSWORD\"", value =>
        {
            IReadOnlyList<string> facts = RuleJson.Names(value);
            return new RequirementRule(story => facts.All(fact => story.Recall(fact) != 0));
        }),
        new("noFact", RuleShape.Names, "none of these facts has happened", "\"FACT_INSULTED_SMITH\"", value =>
        {
            IReadOnlyList<string> facts = RuleJson.Names(value);
            return new RequirementRule(story => facts.All(fact => story.Recall(fact) == 0));
        }),
        new("counter", RuleShape.Ranges, "the counter (action 'count') has this value", """{ "FACT_BEERS_FOR_VINO": 3 }""", value =>
        {
            IReadOnlyDictionary<string, ValueRange> ranges = RuleJson.Ranges(value);
            return ranges.ContainsKey("")
                ? throw RuleJson.Wrong(value, Tr("{ \"name\": number }"))
                : new RequirementRule(story => ranges.All(range => range.Value.Contains(story.Recall(range.Key))));
        }),
        new("cooldown", RuleShape.Cooldown, "this many real minutes have passed since the fact changed (or it never happened)", """{ "fact": "FACT_PRESENT", "minutes": 60 }""", value =>
        {
            string fact = RuleJson.Text(Property(value, "fact"));
            double minutes = RuleJson.Fraction(Property(value, "minutes"));
            return new RequirementRule(story => story.TimeSince(fact) is not { } passed || passed.TotalMinutes >= minutes);
        }),
    ];

    private static RuleKind<RequirementRule> Mission(string name, string help, Func<MissionState, bool> fits) =>
        new(name, RuleShape.Names, help, "\"MIS_LOBART_TURNIPS\"", value =>
        {
            IReadOnlyList<string> missions = RuleJson.Names(value);
            return new RequirementRule(
                story => missions.All(mission => fits(story.StateOf(mission))),
                catalog => RuleCatalog.Demand(missions, catalog.Missions, Tr("mission")));
        });

    private static System.Text.Json.JsonElement Property(System.Text.Json.JsonElement json, string name) =>
        json.ValueKind == System.Text.Json.JsonValueKind.Object && json.TryGetProperty(name, out System.Text.Json.JsonElement value)
            ? value
            : throw RuleJson.Wrong(json, Tr("{ \"fact\": \"name\", \"minutes\": number }"));
}
