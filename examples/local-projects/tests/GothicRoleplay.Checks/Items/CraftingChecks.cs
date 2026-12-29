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

/// <summary>Recipes, stations of the world and orders.</summary>
internal static class CraftingChecks
{
    public static void Run(BehaviorContent content, CheckThat Check)
    {
        CheckShipped(content, Check);
        CheckOrders(Check);
    }

    private static void CheckShipped(BehaviorContent content, CheckThat Check)
    {
        ItemBook shipped = content.Items;
        IReadOnlyDictionary<string, ItemInfo> goods = content.Khorinis.Items;
        // Recipes: learned from items, made at stations of the world.
        Check("Crafting: shipped", shipped.Recipes.Count >= 15 && shipped.Stations.Count >= 7);
        HashSet<string> taught = [.. shipped.Items.Values.SelectMany(item => item.Effects).OfType<RecipeEffect>().SelectMany(effect => effect.Recipes)];
        foreach (System.Text.RegularExpressions.Match lesson in System.Text.RegularExpressions.Regex.Matches(content.Source.Find("dialogues.json")!, "RECIPE_\\w+"))
        {
            taught.Add(lesson.Value);
        }

        foreach ((string id, RecipeDefinition recipe) in shipped.Recipes)
        {
            Check("Crafting: items exist " + id, recipe.Needs.Keys.Append(recipe.Item).All(goods.ContainsKey));
            Check("Crafting: can be learned " + id, taught.Contains(id));
        }

        foreach ((string id, StationDefinition station) in shipped.Stations)
        {
            Check("Crafting: stands in the world " + id, content.Stations.Stations.Exists(place => station.Schemes.Contains(place.Scheme)) || content.Life.Spots.Values.Any(spot => spot.Station == id));
            Check("Crafting: has a recipe " + id, shipped.Recipes.Values.Any(recipe => recipe.Station == id));
        }

        string[] sold = [.. content.Markets.Markets.Values.SelectMany(market => market.Items.Keys)];
        foreach ((string id, ItemDefinition lesson) in shipped.Items.Where(item => item.Value.Effects.OfType<RecipeEffect>().Any()))
            Check("Crafting: recipe is on sale " + id, goods.ContainsKey(id) && sold.Contains(id) && lesson.Name is { Length: > 0 });

        WorldStation anvil = content.Stations.Stations.First(place => place.Scheme == "BSANVIL");
        Check("Crafting: near the anvil", content.Stations.IsNear("bsanvil", new Position(anvil.X + 200, anvil.Y + 50, anvil.Z)));
        Check("Crafting: too far", !content.Stations.IsNear("BSANVIL", new Position(anvil.X + 600, anvil.Y, anvil.Z))
            && !content.Stations.IsNear("BSANVIL", new Position(anvil.X, anvil.Y + 900, anvil.Z)));
        Check("Crafting: station of a model", shipped.StationOf("pan") == "STATION_KITCHEN" && shipped.StationOf("DOOR") is null);
        Check("Crafting: unknown station", Problem("""{ "recipes": { "r": { "name": "R", "station": "z", "item": "X", "needs": { "Y": 1 } } } }""")?.Contains("recipes.r") == true);
        Check("Crafting: something from nothing", Problem($$"""{ {{Table}}, "stations": { "s": { "name": "S", "schemes": ["S"], "animation": "a" } }, "recipes": { "r": { "name": "R", "station": "s", "item": "X" } } }""") is not null);
        Check("Crafting: unknown recipe", Problem("""{ "items": { "X": { "effects": [{ "type": "recipe", "recipes": ["z"] }] } } }""") is not null);
    }

    private static void CheckOrders(CheckThat Check)
    {
        var order = new CraftOrder("anvil", new RecipeDefinition { Seconds = 6 }, 3);
        Check("Order: pieces in time", order.DueAfter(TimeSpan.FromSeconds(5.9)) == 0 && order.DueAfter(TimeSpan.FromSeconds(6)) == 1
            && order.DueAfter(TimeSpan.FromSeconds(13)) == 2 && order.DueAfter(TimeSpan.FromSeconds(90)) == 3 && order.Seconds == 18);
        var bag = new ItemLedger();
        bag.Add("ITMISWORDRAWHOT", 3);
        bag.Add("ITMI_PITCH", 1);
        var needs = new Dictionary<string, int> { ["itmiswordrawhot"] = 2, ["ITMI_PITCH"] = 1 };
        Check("Ledger: enough for one", bag.Has(needs) && !bag.Has(needs, 2));
        Check("Ledger: takes all or nothing", bag.TryTakeAll(needs) && !bag.TryTakeAll(needs) && bag.AmountOf("ITMISWORDRAWHOT") == 1);
        var student = new PlayerCharacter("key", "Uczeń");
        Check("Recipes: learned once", student.Learn("RECIPE_SWORD") && !student.Learn("recipe_sword"));
        student.Restore(new PlayerRecord { Key = "key", Nickname = "Uczeń", Guild = "", World = "", Recipes = ["RECIPE_STEW", "Recipe_Sword"] });
        Check("Recipes: loading keeps new ones", student.Recipes.SetEquals(["RECIPE_SWORD", "RECIPE_STEW"]));
    }
}
