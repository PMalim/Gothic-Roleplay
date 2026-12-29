using System.Text.RegularExpressions;
using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.WorldData;

/// <summary>Fights in a group, reflexes, and the list of all items of the game.</summary>
static class FightChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        Turns(check);
        Tree(content, registry, check);
        Items(content, check);
        RuleFields(check);
        check("Reflex: grows with the skill", AgentDirector.ReactionOf(0) < AgentDirector.ReactionOf(50) && AgentDirector.ReactionOf(50) < AgentDirector.ReactionOf(100) && AgentDirector.ReactionOf(500) < 100);
    }

    /// <summary>One unknown field name breaks the whole form in the panel.</summary>
    private static void RuleFields(Action<string, bool> check)
    {
        string view = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../examples/GothicRoleplay/Panel/Web/js/views/rules.js"));
        var known = new HashSet<string>(typeof(Settings).GetProperties().Select(property => property.Name), StringComparer.OrdinalIgnoreCase);
        foreach (Match group in Regex.Matches(view, "fields: \\[([^\\]]*)\\]"))
        {
            foreach (string field in group.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries).Select(name => name.Trim('"')))
            {
                check($"Panel: rules know {field}", known.Contains(field));
            }
        }
    }

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

    private static void Turns(Action<string, bool> check)
    {
        var turns = new StrikeTurns<string, string>();
        check("Turns: two at once", turns.Take("jan", "a", At(0), 2) && turns.Take("jan", "b", At(0), 2) && !turns.Take("jan", "c", At(1), 2));
        check("Turns: each target has its own", turns.Take("ola", "c", At(1), 2));
        check("Turns: the same one goes on", turns.Take("jan", "a", At(2), 2));
        turns.GiveUp("jan", "a");
        check("Turns: given up", turns.Take("jan", "c", At(2), 2) && !turns.Take("jan", "a", At(2), 2));
        check("Turns: whoever left loses it", turns.Take("jan", "a", At(3), 2));
        turns.Forget("jan");
        check("Turns: a dead target frees all", turns.Take("jan", "d", At(3), 1));
    }

    private static void Tree(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        Node fight = new TreeBuilder(registry, content.Trees).Build(NodeDefinition.Create("Use", "walka", new { tree = "TREE_COMBAT_MELEE", with = new { target = "enemy" } }), new Dictionary<string, System.Text.Json.JsonElement>
        {
            ["reach"] = System.Text.Json.JsonSerializer.SerializeToElement(150),
        });
        string[] types = [.. BehaviorTree.Walk(fight).Select(node => node.Type)];
        Node ways = BehaviorTree.Walk(fight).First(node => node.Type == "Selector");
        check("Fight: whoever cannot get there does not leave", ways.Children[^1] is { Type: "Sequence" } last && last.Children.Select(node => node.Type).SequenceEqual(["Face", "Wait"]));
        check("Fight: strikes, guards and waits for a turn", types.Count(type => type == "HoldGuard") == 2 && types.Count(type => type == "StrikeTurn") == 2 && types.Count(type => type == "Attack") == 2);
    }

    private static void Items(BehaviorContent content, Action<string, bool> check)
    {
        IReadOnlyDictionary<string, ItemInfo> items = content.Khorinis.Items;
        foreach (ItemKind kind in Enum.GetValues<ItemKind>())
        {
            check($"Items: some are {kind}", items.Values.Any(item => item.Kind == kind));
        }

        check("Items: all of the game", items.Count > 850 && items.Values.All(item => item.Name.Length > 0));
        check("Items: a sword tells its damage", items["ITMW_1H_BAU_AXE"] is { Kind: ItemKind.MeleeWeapon, Facts: { } sickle } && sickle.Contains("Obrażenia: 7"));
        check("Items: an armour tells its protection", items["ITAR_PAL_M"] is { Kind: ItemKind.Armor, Facts: { } armor } && armor.Contains("Obrona przed bronią: 100"));
        check("Items: a rune and its scroll", items["ITRU_FIREBOLT"].Kind == ItemKind.Rune && items["ITSC_FIREBOLT"].Kind == ItemKind.Scroll);
        check("Items: quest things have no price", items["ITKE_HOTEL"] is { HasPrice: false });
        check("Items: a name alone uses nothing up", !new GothicRoleplay.Items.ItemDefinition { Name = "Miecz" }.DoesSomething && content.Items.Items.Values.All(item => item.DoesSomething || item.Value is not null));
    }
}
