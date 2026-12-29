using System.Text.Json;

namespace GothicRoleplay.Rules.Actions;

/// <summary>Actions: relations and the guild.</summary>
internal static class RelationActions
{
    public static IReadOnlyList<RuleKind<ActionRule>> All { get; } =
    [
        new("affinity", RuleShape.Amounts, "changes the affinity of the speaker (a number) or of other characters", """{ "bau_951_hilda": 10 }""", value =>
        {
            IReadOnlyDictionary<string, int> changes = Changes(value);
            return new ActionRule(story => Each(changes, story.ChangeAffinity))
            {
                Check = catalog =>
                {
                    foreach (string npc in changes.Keys)
                    {
                        catalog.DemandNpc(npc);
                    }
                },
            };
        }),
        new("reputation", RuleShape.Amounts, "changes the reputation in the speaker's group (a number) or in others", """{ "FAC_KHORINIS": -5 }""", value =>
        {
            IReadOnlyDictionary<string, int> changes = Changes(value);
            return new ActionRule(story => Each(changes, story.ChangeReputation))
            {
                Check = catalog => RuleCatalog.Demand(changes.Keys.Where(name => name.Length > 0), catalog.Communities, Tr("communities")),
            };
        }),
        new("guild", RuleShape.Text, "takes the player into a guild (settings.json)", "\"GIL_MIL\"", value =>
        {
            string guild = RuleJson.Text(value);
            return new ActionRule(story => story.Join(guild)) { Check = catalog => RuleCatalog.Demand([guild], catalog.Guilds, Tr("guild")) };
        }),
        new("attack", RuleShape.Flag, "the speaker ends the conversation and attacks together with the group", "true", value =>
            RuleJson.Flag(value) ? new ActionRule(story => story.Attack()) { TakesOver = true } : new ActionRule(_ => { })),
    ];

    private static IReadOnlyDictionary<string, int> Changes(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number ? new Dictionary<string, int> { [""] = RuleJson.Number(value) } : RuleJson.Amounts(value);

    private static void Each(IReadOnlyDictionary<string, int> changes, Action<string, int> act)
    {
        foreach ((string name, int amount) in changes)
        {
            act(name, amount);
        }
    }
}
