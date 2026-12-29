namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: items, gold and what the player wears.</summary>
internal static class ItemRequirements
{
    public const string Gold = "ITMI_GOLD";

    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("item", RuleShape.Items, "has these items (at least this many)", """{ "ITFO_BREAD": 2 }""", value =>
        {
            IReadOnlyDictionary<string, int> items = RuleJson.Items(value);
            return new RequirementRule(
                story => items.All(item => story.AmountOf(item.Key) >= item.Value),
                catalog => RuleCatalog.Demand(items.Keys, catalog.Items, Tr("item")));
        }),
        new("noItem", RuleShape.Names, "has none of these items", "\"ITKE_LOCKPICK\"", value =>
        {
            IReadOnlyList<string> items = RuleJson.Names(value);
            return new RequirementRule(
                story => items.All(item => story.AmountOf(item) == 0),
                catalog => RuleCatalog.Demand(items, catalog.Items, Tr("item")));
        }),
        new("gold", RuleShape.Range, "has this much gold", "50", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => range.Contains(story.AmountOf(Gold)));
        }),
        new("wears", RuleShape.Names, "wears or carries in a scabbard one of these items", "\"ITAR_MIL_L\"", value =>
        {
            IReadOnlyList<string> items = RuleJson.Names(value);
            return new RequirementRule(
                story => items.Any(story.Wears),
                catalog => RuleCatalog.Demand(items, catalog.Items, Tr("item")));
        }),
    ];
}
