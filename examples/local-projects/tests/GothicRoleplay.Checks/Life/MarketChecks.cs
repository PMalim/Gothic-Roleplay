using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Rules;
using GothicRoleplay.Storage;
using GothicRoleplay.Trading;

/// <summary>Markets: what lies on them, when it comes back, and what is refused.</summary>
static class MarketChecks
{
    private const string Cheese = "ITFO_CHEESE";

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Restock(check);
        Refusals(content, check);
        Upgrade(check);
        check("Market: Hilda has five cheeses", content.Markets.Find("market_hilda")!.Items[Cheese] is { Amount: 5, Minutes: 30 });
    }

    private static MarketDefinition Market(string items, int minutes = 60) =>
        JsonSerializer.Deserialize<MarketDefinition>($$"""{ "name": "Targowisko", "restockMinutes": {{minutes}}, "items": {{items}} }""", Json.Options)!;

    private static void Restock(Action<string, bool> check)
    {
        static TimeSpan At(double minutes) => TimeSpan.FromMinutes(minutes);
        MarketDefinition market = Market("""{ "ITFO_CHEESE": { "amount": 5, "minutes": 10 }, "ITFO_BREAD": { "amount": 2 } }""");
        var stock = new MarketStock();
        check("Market: full at the start", stock.AmountOf(Cheese, market, At(0)) == 5 && stock.RestockIn(Cheese, market, At(0)) is null);
        check("Market: cannot take too many", !stock.TryTake(Cheese, 6, market, At(0)) && !stock.TryTake(Cheese, 0, market, At(0)) && !stock.TryTake(Cheese, -1, market, At(0)));
        check("Market: three bought, two left", stock.TryTake("itfo_cheese", 3, market, At(1)) && stock.AmountOf(Cheese, market, At(2)) == 2);
        check("Market: a second purchase does not start the time again", stock.TryTake(Cheese, 2, market, At(9)) && stock.RestockIn(Cheese, market, At(9)) == At(2));
        check("Market: sold out is not shown", stock.Goods(market, At(10)).Select(item => item.Key).SequenceEqual(["ITFO_BREAD"]));
        check("Market: all five are back", stock.AmountOf(Cheese, market, At(11)) == 5);
        check("Market: and the next time starts from the next purchase", stock.TryTake(Cheese, 1, market, At(20)) && stock.AmountOf(Cheese, market, At(29)) == 4 && stock.AmountOf(Cheese, market, At(30)) == 5);

        check("Market: bread waits for the time of the market", stock.TryTake("ITFO_BREAD", 2, market, At(100)) && stock.AmountOf("ITFO_BREAD", market, At(159)) == 0 && stock.AmountOf("ITFO_BREAD", market, At(160)) == 2);
        stock.Add("ITMW_X", 2, market, At(200));
        check("Market: sold items can be bought back for some time", stock.AmountOf("ITMW_X", market, At(259)) == 2 && stock.Goods(market, At(260)).All(item => item.Key != "ITMW_X"));

        stock.TryTake(Cheese, 3, market, At(300));
        MarketDefinition faster = Market("""{ "ITFO_CHEESE": { "amount": 8, "minutes": 2 }, "ITFO_BREAD": { "amount": 9 } }""");
        check("Market: changes made in the panel work at once", stock.AmountOf("ITFO_BREAD", faster, At(301)) == 9 && stock.AmountOf(Cheese, faster, At(301)) == 2 && stock.AmountOf(Cheese, faster, At(302)) == 8);
    }

    private static void Refusals(BehaviorContent content, Action<string, bool> check)
    {
        void Refuses(string name, MarketDefinition market, string hint)
        {
            try
            {
                new MarketBook { Markets = { ["x"] = market } }.Check(content.Khorinis.Items);
                check($"Market refused: {name}", hint.Length == 0);
            }
            catch (InvalidDataException error)
            {
                check($"Market refused: {name} ({error.Message})", hint.Length > 0 && error.Message.Contains(hint));
            }
        }

        Refuses("correct one passes", Market("""{ "ITFO_CHEESE": { "amount": 5 } }"""), "");
        Refuses("an empty one passes", Market("{}"), "");
        Refuses("unknown item", Market("""{ "ITFO_CHEESSE": {} }"""), Cheese);
        Refuses("item without a price", Market("""{ "ITKE_INNOS_MIS": {} }"""), "no price");
        Refuses("no pieces", Market("""{ "ITFO_CHEESE": { "amount": 0 } }"""), "one piece");
        Refuses("no time", Market("""{ "ITFO_CHEESE": { "minutes": 0 } }"""), "one minute");
        Refuses("no time for all", Market("{}", minutes: 0), "restockMinutes");

        var book = new MarketBook { Markets = { ["x"] = Market("{}") } };
        StoryActions opens = JsonSerializer.Deserialize<StoryActions>("""{ "market": "X" }""", Json.Options)!;
        check("Market: a warning when nobody opens it", book.Warnings([]).Count() == 1 && !book.Warnings([opens]).Any());
        try
        {
            opens.Check(content.Catalog);
            check("Market: a dialogue cannot open an unknown one", false);
        }
        catch (InvalidDataException error)
        {
            check("Market: a dialogue cannot open an unknown one", error.Message.Contains("market"));
        }
    }

    private static void Upgrade(Action<string, bool> check)
    {
        static JsonNode Upgraded(string path, string section, string body) => JsonNode.Parse(ContentUpgrade.Upgrade(new ContentEntry(new EntryKey(path, section, "a"), EntryShape.Map, 0, body)).Body)!;
        void Becomes(string name, string path, string section, string before, string after) =>
            check($"Old trade: {name}", JsonNode.DeepEquals(Upgraded(path, section, before), JsonNode.Parse(after)));

        Becomes("goods of a person", "npcs/jan.json", "", """{ "name": "Jan", "goods": { "ITFO_BEER": 2 } }""", """{ "name": "Jan" }""");
        Becomes("goods of a resident", "khorinis.json", "Residents", """{ "Name": "Jan", "Goods": { "ITFO_BEER": 2 } }""", """{ "Name": "Jan" }""");
        Becomes("reward of a mission", "missions.json", "missions", """{ "title": "X", "reward": { "gold": 3, "trade": ["FAC_LOBART"] } }""", """{ "title": "X", "reward": { "gold": 3 } }""");
        Becomes("requirements of a dialogue", "dialogues.json", "dialogues", """{ "player": "A", "text": "B", "when": { "any": [{ "canTrade": true }, { "score": 3 }], "hasGoods": true } }""", """{ "player": "A", "text": "B", "when": { "any": [{}, { "score": 3 }] } }""");
        Becomes("rules of prices", "settings.json", "trade", """{ "minimumScore": 5, "buy": 2, "restockHours": 3, "extraGoods": {} }""", """{ "buy": 2 }""");
        Becomes("other settings stay", "settings.json", "other", """{ "trade": 1 }""", """{ "trade": 1 }""");
    }
}
