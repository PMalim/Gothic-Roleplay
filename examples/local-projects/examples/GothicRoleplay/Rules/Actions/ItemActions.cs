using GothicRoleplay.Rules.Requirements;

namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: items and gold.</summary>
internal static class ItemActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        new("give", RuleShape.Items, "gives items to the player", """{ "ITFO_BEER": 1 }""", value =>
        {
            IReadOnlyDictionary<string, int> items = RuleJson.Items(value);
            return new ActionRule(story => Each(items, story.Give)) { Check = catalog => Known(items, catalog) };
        }),
        new("take", RuleShape.Items, "takes items; the line is greyed out when the player does not have them", """{ "ITPL_BEET": 5 }""", value =>
        {
            IReadOnlyDictionary<string, int> items = RuleJson.Items(value);
            return new ActionRule(story => Each(items, story.Take)) { Check = catalog => Known(items, catalog), Costs = items };
        }),
        new("gold", RuleShape.Number, "gives gold, and a negative number takes it", "-20", value =>
        {
            int amount = RuleJson.Number(value);
            return amount >= 0
                ? new ActionRule(story => story.Give(ItemRequirements.Gold, Math.Max(1, amount)))
                : new ActionRule(story => story.Take(ItemRequirements.Gold, -amount))
                {
                    Costs = new Dictionary<string, int> { [ItemRequirements.Gold] = -amount },
                };
        }),
    ];

    private static void Each(IReadOnlyDictionary<string, int> items, Action<string, int> act)
    {
        foreach ((string item, int amount) in items)
        {
            act(item, amount);
        }
    }

    private static void Known(IReadOnlyDictionary<string, int> items, RuleCatalog catalog) =>
        RuleCatalog.Demand(items.Keys, catalog.Items, Tr("item"));
}
