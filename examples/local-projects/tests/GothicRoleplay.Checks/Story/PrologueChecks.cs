using System.Text.Json;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Trading;

/// <summary>The answers of a new character: what they give and what is refused.</summary>
static class PrologueChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Content(content, check);
        Refusals(content, check);
        Kit(check);
        Perks(check);
    }

    private static T Read<T>(string text) => JsonSerializer.Deserialize<T>(text, Json.Options)!;

    private static void Content(BehaviorContent content, Action<string, bool> check)
    {
        PrologueBook book = content.Prologue;
        check("Prologue: there is a choice", book.IsPlayed && book.Homes.Count >= 4 && book.Callings.Count >= 4);
        check("Prologue: everybody is asked and answered", book.Homes.Values.All(home => home.Reply.Length > 0) && book.Callings.Values.All(calling => calling.Reply.Length > 0) && book.Scene.Greeting.Count > 0);
        check("Prologue: every home gives a perk", book.Homes.Values.All(home => home.Perks.Lines().Any()));
        check("Prologue: homes differ", book.Homes.Values.Select(home => OriginText.Of(home, home.Guild, id => id)).Distinct().Count() == book.Homes.Count);
        check("Prologue: nobody starts naked or unarmed", book.Callings.Values.All(calling => new[] { false, true }.All(isFemale =>
            StartKit.Of(calling.Items, isFemale).Gear is { } gear && gear.ContainsKey("armor") && gear.ContainsKey("melee"))));
        check("Prologue: women do not get the outfits of men", book.Callings.Values.All(calling =>
            StartKit.Of(calling.Items, true).Gear["armor"].Contains("BABE", StringComparison.Ordinal) && !StartKit.Of(calling.Items, false).Gear["armor"].Contains("BABE", StringComparison.Ordinal)));
        check("Prologue: the starting weapon is not too heavy", book.Callings.Values.All(calling =>
            StartKit.Of(calling.Items, false).Gear.Where(gear => gear.Key != "armor").All(gear => content.Khorinis.Items[gear.Value].Gear!.Requires.All(need => need.Value <= 10))));
        check("Prologue: nobody starts among enemies", book.Homes.Values.All(home =>
            home.Arrival is null || content.Settings.Communities.Where(place => home.Reputation.GetValueOrDefault(place.Key) < 0)
                .All(place => place.Value.Territory.All(area => Math.Pow(area.X - home.Arrival.X, 2) + Math.Pow(area.Z - home.Arrival.Z, 2) > area.Radius * area.Radius))));
        check("Prologue: an unknown home gives nothing", book.PerksOf(null) == OriginPerks.None && book.PerksOf("") == OriginPerks.None && book.PerksOf("atlantis") == OriginPerks.None);
        check("Prologue: names do not depend on the case", book.HomeOf("home_farm") is not null && book.CallingOf("calling_smith") is not null);
        check("Prologue: dialogues can ask about it", book.Facts.Contains("home.HOME_FARM") && book.Facts.Contains("calling.CALLING_SMITH"));
    }

    private static void Refusals(BehaviorContent content, Action<string, bool> check)
    {
        void Refuses(string name, string text, string hint)
        {
            try
            {
                Read<PrologueBook>(text).Check(content.Catalog);
                check($"Prologue refused: {name}", hint.Length == 0);
            }
            catch (InvalidDataException error)
            {
                check($"Prologue refused: {name} ({error.Message})", hint.Length > 0 && error.Message.Contains(hint));
            }
        }

        static string Home(string more) => $$"""{ "homes": { "a": { "name": "A", "player": "A" {{more}} } } }""";
        static string Calling(string more) => $$"""{ "callings": { "a": { "name": "A", "player": "A" {{more}} } } }""";
        Refuses("an empty one passes", "{}", "");
        Refuses("a home alone passes", Home(""), "");
        Refuses("unknown guild", Home(""", "guild": "GIL_BUA" """), "GIL_BAU");
        Refuses("unknown group", Home(""", "reputation": { "FAC_LOBRT": 5 } """), "FAC_LOBART");
        Refuses("too much reputation", Home(""", "reputation": { "FAC_LOBART": 500 } """), "100");
        Refuses("a negative multiplier", Home(""", "perks": { "buyPrice": -1 } """), "homes.a");
        Refuses("unknown item", Calling(""", "items": [{ "item": "ITFO_APLE" }] """), "ITFO_APPLE");
        Refuses("no pieces", Calling(""", "items": [{ "item": "ITFO_APPLE", "amount": 0 }] """), "callings.a");
        Refuses("an apple on the head", Calling(""", "items": [{ "item": "ITFO_APPLE", "wear": true }] """), "ITFO_APPLE");
        Refuses("unknown recipe", Calling(""", "recipes": ["RECIPE_DAGGR"] """), "RECIPE_DAGGER");
        Refuses("no name", """{ "homes": { "a": { "player": "A" } } }""", "name");
        Refuses("nobody asks", """{ "homes": { "a": { "name": "A", "player": "A" } }, "callings": { "a": { "name": "A", "player": "A" } } }""", "captain");
    }

    private static void Kit(Action<string, bool> check)
    {
        StartItem[] items = Read<StartItem[]>("""
            [{ "item": "itar_vlk_l", "female": "ITAR_VLKBABE_L", "wear": true }, { "item": "ITRW_BOW_L_01", "wear": true }, { "item": "ITRW_ARROW", "amount": 20 }, { "item": "ITRW_ARROW", "amount": 5 }, { "item": "ITMW_1H_VLK_DAGGER" }]
            """);
        PlayerInventory man = StartKit.Of(items, false);
        check("Start: the same items add up", man.Items["ITRW_ARROW"] == 25 && man.Items.Count == 4);
        check("Start: only the marked ones are worn", man.Gear.Count == 2 && man.Gear["armor"] == "ITAR_VLK_L" && man.Gear["ranged"] == "ITRW_BOW_L_01");
        check("Start: a woman gets the replacement", StartKit.Of(items, true).Gear["armor"] == "ITAR_VLKBABE_L" && !StartKit.Of(items, true).Items.ContainsKey("ITAR_VLK_L"));
        check("Start: arrows are not worn", StartKit.SlotOf("ITRW_ARROW") is null && StartKit.SlotOf("ITFO_APPLE") is null);
    }

    private static void Perks(Action<string, bool> check)
    {
        var trade = new TradeRules();
        var cheap = new OriginPerks { BuyPrice = 0.9 };
        var good = new OriginPerks { SellPrice = 1.25 };
        var greedy = new OriginPerks { SellPrice = 10, BuyPrice = 0.1 };
        check("Perks: cheaper buying", trade.PriceToBuy(100, false, cheap) == 90 && trade.PriceToBuy(100, false, OriginPerks.None) == 100);
        check("Perks: better selling", trade.PriceToSell("ITMW_X", 1000, false, good) == 187 && trade.PriceToSell("ITMW_X", 1000, false, OriginPerks.None) == 150);
        check("Perks: never a profit from buying and selling", Enumerable.Range(1, 200).All(value => trade.PriceToSell("ITMW_X", value, true, greedy) <= trade.PriceToBuy(value, true, greedy)));
        check("Perks: nothing special says nothing", !OriginPerks.None.Lines().Any() && cheap.Lines().Single().Contains("-10%", StringComparison.Ordinal));
    }
}
