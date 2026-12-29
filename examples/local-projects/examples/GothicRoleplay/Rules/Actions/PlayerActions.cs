using System.Text.Json;
using GothicRoleplay.Items;

namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: health, attributes, recipes and everything items can do.</summary>
internal static class PlayerActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        new("heal", RuleShape.Number, "heals this percentage of health", "100", value =>
            Effects([new HealthEffect { Percent = RuleJson.Number(value) }])),
        new("raise", RuleShape.Amounts, "changes attributes for good (names as in the requirement 'stats')", """{ "strength": 2 }""", value =>
            Effects([.. RuleJson.Amounts(value).Select(raise => new RaiseEffect { Attribute = RuleJson.Choice<PlayerAttribute>(raise.Key), Amount = raise.Value })])),
        new("learn", RuleShape.Names, "teaches recipes (crafting.json)", "\"RECIPE_DAGGER\"", value =>
            Effects([new RecipeEffect { Recipes = [.. RuleJson.Names(value)] }])),
        new("effects", RuleShape.Effects, "any effects from items.json: bonus, mana, sound, visual (docs/items.md)", """[{ "type": "bonus", "bonus": "BONUS_SPRINT" }]""", value =>
            Effects(value.Deserialize<ItemEffect[]>(Json.Options) ?? [])),
        new("teleport", RuleShape.Point, "ends the conversation and moves the player", """{ "x": 12750, "y": 1800, "z": -16600, "angle": 180 }""", value =>
        {
            PointDef point = value.Deserialize<PointDef>(Json.Options)!;
            return new ActionRule(story => story.Teleport(point.ToPosition(), point.Angle)) { TakesOver = true };
        }),
    ];

    private static ActionRule Effects(IReadOnlyList<ItemEffect> effects) => new(story => story.Apply(effects))
    {
        Check = catalog =>
        {
            foreach (ItemEffect effect in effects)
            {
                effect.Check(Tr("effect"), catalog.Book);
            }
        },
    };
}
