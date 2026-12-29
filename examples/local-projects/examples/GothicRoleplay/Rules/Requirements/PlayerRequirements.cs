using GothicRoleplay.Items;

namespace GothicRoleplay.Rules.Requirements;

/// <summary>Requirements: attributes, health, knowledge and state of the player.</summary>
internal static class PlayerRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("stats", RuleShape.Ranges, "attributes: maxHealth, maxMana, strength, dexterity, oneHanded, twoHanded, bow, crossbow, magicLevel", """{ "strength": 30 }""", value =>
        {
            KeyValuePair<PlayerAttribute, ValueRange>[] stats =
            [
                .. RuleJson.Ranges(value).Select(range => KeyValuePair.Create(RuleJson.Choice<PlayerAttribute>(range.Key), range.Value)),
            ];
            return new RequirementRule(story => stats.All(stat => stat.Value.Contains(story.ValueOf(stat.Key))));
        }),
        new("health", RuleShape.Range, "health in percent", """{ "max": 50 }""", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => range.Contains(story.Health * 100 / Math.Max(1, story.MaxHealth)));
        }),
        new("armed", RuleShape.Flag, "holds a weapon in the hand", "false", value =>
        {
            bool expected = RuleJson.Flag(value);
            return new RequirementRule(story => story.IsArmed == expected);
        }),
        new("recipe", RuleShape.Names, "knows these recipes (crafting.json)", "\"RECIPE_DAGGER\"", value =>
        {
            IReadOnlyList<string> recipes = RuleJson.Names(value);
            return new RequirementRule(
                story => recipes.All(story.Knows),
                catalog => RuleCatalog.Demand(recipes, catalog.Book.Recipes.Keys, Tr("recipe")));
        }),
        new("bonus", RuleShape.Names, "one of these bonuses works on the player (items.json)", "\"BONUS_DRUNK\"", value =>
        {
            IReadOnlyList<string> bonuses = RuleJson.Names(value);
            return new RequirementRule(
                story => bonuses.Any(story.HasBonus),
                catalog => RuleCatalog.Demand(bonuses, catalog.Book.Bonuses.Keys, Tr("bonus")));
        }),
        new("playHours", RuleShape.Range, "has spent so many hours on the server", "5", value =>
        {
            ValueRange range = ValueRange.Read(value);
            return new RequirementRule(story => range.Contains((int)story.PlayHours));
        }),
    ];
}
