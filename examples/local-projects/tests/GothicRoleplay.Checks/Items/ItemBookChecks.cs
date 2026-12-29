using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;
using static ItemBench;

/// <summary>The shipped book of items and mistakes in it.</summary>
internal static class ItemBookChecks
{
    public static void Run(BehaviorContent content, CheckThat Check)
    {
        ItemBook shipped = content.Items;
        Check("Items: shipped book", shipped.Items.Count > 100 && shipped.Items.Values.Sum(item => item.Effects.Count) > 100);
        Check("Items: read from the game", shipped.Find("itpo_health_01")!.Effects is [HealthEffect { Amount: 50 }]);
        Check("Items: raised for good", shipped.Find("ITPO_PERM_STR")!.Effects is [RaiseEffect { Attribute: PlayerAttribute.Strength, Amount: 3 }]);
        Check("Items: sprint from the game", shipped.Find("ITPO_SPEED")!.Effects is [BonusEffect { Bonus: "BONUS_SPRINT", Seconds: 300 }]);
        Check("Items: purse", shipped.Find("ITSE_GOLDPOCKET25")!.Effects is [GiveEffect { Item: "ITMI_GOLD", Amount: 25 }]);
        Check("Items: conditional effects are left out", shipped.Find("ITFO_APPLE")!.Effects is [HealthEffect { Amount: 3 }, StaminaEffect]);
        Check("Items: own file wins", shipped.Find("ITFO_STEW")!.Effects.Count == 3 && shipped.Find("ITMI_LUTE")!.Reusable);
        Check("Items: letters stay with the game", shipped.Find("ITWR_MAP_NEWWORLD") is null && !shipped.Items.Values.Any(item => item.Animation == "map"));
        foreach ((string id, ItemDefinition definition) in shipped.Items)
        {
            IReadOnlyList<string> lines = definition.Describe(shipped);
            Check("Items: fits on the card " + id, lines.Count <= 7 && lines.All(line => line.Count(c => c == '|') == 1), string.Join("; ", lines));
        }

        Check("Items: description", shipped.Find("ITFO_FISHSOUP")!.Describe(shipped).SequenceEqual(["Health|+10", "Stamina|+30", "Sytość|1 min", "Health +2/s|"]),
            string.Join("; ", shipped.Find("ITFO_FISHSOUP")!.Describe(shipped)));

        Check("Items: valid", Problem($$"""{ {{Table}}, "items": { "X": { "animation": "A", "effects": [{ "bonus": "B", "type": "bonus" }] } } }""") is null);
        Check("Items: unknown animation", Problem($$"""{ {{Table}}, "items": { "X": { "animation": "z" } } }""")?.Contains("items.X") == true);
        Check("Items: unknown bonus", Problem($$"""{ {{Table}}, "items": { "X": { "effects": [{ "type": "bonus", "bonus": "z" }] } } }""") is not null);
        Check("Items: unknown effect", Problem("""{ "items": { "X": { "effects": [{ "type": "explode" }] } } }""") is not null);
        Check("Items: misspelled field", Problem("""{ "items": { "X": { "cooldwn": 5 } } }""") is not null);
        Check("Items: empty heal", Problem("""{ "items": { "X": { "effects": [{ "type": "health" }] } } }""") is not null);
        Check("Items: chance above one", Problem("""{ "items": { "X": { "effects": [{ "type": "message", "text": "a", "chance": 25 }] } } }""") is not null);
    }
}
