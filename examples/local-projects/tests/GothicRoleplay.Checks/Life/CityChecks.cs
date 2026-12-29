using GothicOnline;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.Players;
using GothicRoleplay.WorldData.Relief;

/// <summary>Gates, rounds, locks, exchanges, houses, events and weather, without a server.</summary>
internal static class CityChecks
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckGates(content, check);
        CheckPatrol(check);
        CheckLocks(check);
        CheckExchange(check);
        CheckInvites(check);
        CheckLeases(check);
        CheckEvents(check);
        CheckBody(check);
        CheckWorld(content, check);
    }

    private static void CheckGates(BehaviorContent content, Action<bool, string> check)
    {
        foreach ((string id, Gate gate) in content.Life.Gates)
        {
            check(gate.Covers(gate.Position) && !gate.Covers(gate.Back.ToPosition()), $"gate {id}: whoever is sent back is out of it");
            check(!gate.Open.IsMet(new FakeStory()), $"gate {id}: a stranger stays outside");
            check(gate.Open.IsMet(new FakeStory { Guild = "GIL_MIL" }), $"gate {id}: the guard goes in");
            check(gate.Open.IsMet(new FakeStory { Worn = { "ITAR_BAU_L" } }), $"gate {id}: a farmer goes in");
            check(gate.Open.IsMet(new FakeStory { Reputations = { ["FAC_KHORINIS"] = 20 } }), $"gate {id}: a citizen goes in");
            var bribing = new FakeStory { Bag = { ["ITMI_GOLD"] = 100 } };
            content.Dialogues.Dialogues["DIA_GATE_BRIBE"].Do.Run(bribing);
            check(gate.Open.IsMet(bribing) && bribing.AmountOf("ITMI_GOLD") == 0, $"gate {id}: gold opens it");
        }

        Gate main = content.Life.Gates["GATE_CITY_MAIN"];
        check(!main.IsInside(new Position(7975, 333, -6612)) && main.IsInside(new Position(8032, 320, -6172)), "gate: which side is which");
        Gate market = content.Life.Gates["GATE_CITY_MARKET"];
        check(!market.IsInside(new Position(12016, 259, 6660)) && market.IsInside(new Position(10044, 320, 4239)), "gate: the market lies inside");
    }

    private static void CheckPatrol(Action<bool, string> check)
    {
        var life = new PlayerLife(new PlayerMemory(), new LifeRules());
        check(life.Patrol.Length == 0, "round: none at first");
        life.StartPatrol("PATROL_A", Now);
        check(life.Patrol == "PATROL_A" && life.Post == 0, "round: starts at the first post");
        life.VisitPost(Now);
        life.VisitPost(Now);
        check(life.Post == 2, "round: goes from post to post");
        life.StartPatrol("PATROL_B", Now);
        check(life.Patrol == "PATROL_B" && life.Post == 0, "round: only one at a time");
        life.EndPatrol();
        check(life.Patrol.Length == 0, "round: ends");
    }

    private static void CheckLocks(Action<bool, string> check)
    {
        var work = new LockWork(5, new Random(3));
        var known = new List<bool>();
        int turns = 0;
        LockTurn last = LockTurn.Held;
        while (last != LockTurn.Opened && turns++ < 200)
        {
            bool isRight = work.Held < known.Count && known[work.Held];
            int held = work.Held;
            last = work.Turn(isRight, 1, 0.5);
            if (last == LockTurn.Slipped)
            {
                check(work.Held == 0, "lock: a mistake starts it over");
                known.RemoveRange(held, known.Count - held);
                known.Add(true);
            }
            else if (held == known.Count)
            {
                known.Add(false);
            }
        }

        check(last == LockTurn.Opened && turns < 30, $"lock: learning the order opens it ({turns})");
        var one = new LockWork(1, new Random(1));
        LockTurn first = one.Turn(true, 0, 0.5);
        check(first == LockTurn.Opened || one.Turn(false, 0, 0.5) == LockTurn.Opened, "lock: one pin, one of two turns");
        check(first == LockTurn.Opened || first == LockTurn.Broken, "lock: a pick can break");
        var rules = new TheftRules();
        check(rules.ChanceFor(20, 20) == 0.5 && rules.ChanceFor(0, 100) == 0.05 && rules.ChanceFor(200, 0) == 0.95, "pocket: chances have limits");
        check(rules.BreakFor(100) < rules.BreakFor(10), "lock: a light hand breaks fewer picks");
    }

    private static void CheckInvites(Action<bool, string> check)
    {
        static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
        var invites = new TradeInvites();
        check(invites.TryAsk("a", "b", At(0)) && invites.To("b") is { From: "a" } && invites.To("a") is null, "trade: an invitation waits");
        check(!invites.TryAsk("c", "b", At(1)), "trade: one question at a time");
        invites.Refuse(invites.To("b")!, At(2));
        check(!invites.TryAsk("a", "b", At(3)) && invites.TryAsk("c", "b", At(3)), "trade: the refused one waits, others may ask");
        check(invites.TakeExpired(At(32)).Count == 0 && invites.TakeExpired(At(33)).Single().From == "c", "trade: an invitation expires");
        check(invites.TryAsk("a", "b", At(33)), "trade: after a while one may ask again");
        invites.TryAsk("a", "d", At(34));
        check(invites.To("b") is null && invites.To("d") is not null, "trade: a new question replaces the old one");
        check(invites.Forget("a").Count == 1 && invites.To("d") is null, "trade: whoever leaves takes the question along");
    }

    private static void CheckExchange(Action<bool, string> check)
    {
        var exchange = new Exchange("a", "b");
        exchange.Agree("a");
        check(!exchange.Agree("b"), "exchange: nothing for nothing is no exchange");
        exchange.Disagree();
        exchange.Set("a", "ITMI_GOLD", 500, 120);
        check(exchange.OfferOf("a")["itmi_gold"] == 120, "exchange: nobody offers more than they have");
        check(!exchange.Agree("b") && exchange.HasAgreed("b"), "exchange: one consent is not enough");
        int seen = exchange.Version;
        exchange.Set("a", "ITMI_GOLD", 100, 120);
        check(exchange.Version != seen, "exchange: a consent belongs to one version");
        check(!exchange.HasAgreed("b") && exchange.OfferOf("a")["ITMI_GOLD"] == 100, "exchange: a change takes the consent back");
        check(!exchange.Agree("a") && exchange.Agree("b"), "exchange: both agree");
        exchange.Set("a", "ITMI_GOLD", 100, 120);
        check(exchange.HasAgreed("a"), "exchange: the same offer again changes nothing");
        exchange.TakeBack("a");
        check(!exchange.HasAgreed("a") && exchange.HasAgreed("b"), "exchange: only the own consent is taken back");
        exchange.Set("a", "ITMI_GOLD", 0, 120);
        check(exchange.IsEmpty && exchange.Partner("a") == "b" && !exchange.Has("c"), "exchange: an offer can be taken back");
    }

    private static void CheckLeases(Action<bool, string> check)
    {
        var book = new LeaseBook();
        string place = LeaseBook.OfHouse("HOUSE_A");
        TimeSpan week = TimeSpan.FromDays(7);
        TimeSpan most = TimeSpan.FromDays(20);
        check(book.Extend(place, "a", "Ala", week, most, Now) is not null && book.Of(place, Now)?.OwnerKey == "a", "house: bought");
        check(book.Extend(place, "b", "Bob", week, most, Now) is null, "house: nobody else buys it");
        check(book.Extend(place, "a", "Ala", week, most, Now)?.Until == Now.AddDays(14) && book.Extend(place, "a", "Ala", week, most, Now) is null, "house: the tax adds up to a limit");
        check(book.OwnedBy("a", LeaseBook.OfHouse(""), Now) is not null && book.OwnedBy("a", LeaseBook.OfStall(""), Now) is null, "house: a house is not a stall");
        check(book.Of(place, Now.AddDays(15)) is null && book.Extend(place, "b", "Bob", week, most, Now.AddDays(15)) is not null, "house: free again without the tax");
        book.SetPrice("a", "ITFO_BREAD", 7);
        check(book.PriceOf("a", "itfo_bread") == 7 && book.PriceOf("b", "ITFO_BREAD") == 0, "stall: everybody has own prices");
        book.SetPrice("a", "ITFO_BREAD", 0);
        check(book.PriceOf("a", "ITFO_BREAD") == 0, "stall: no price, not for sale");
    }

    private static void CheckEvents(Action<bool, string> check)
    {
        for (int fighters = 2; fighters <= 9; fighters++)
        {
            var bracket = new Bracket(Enumerable.Range(1, fighters).Select(number => number.ToString()));
            int bouts = 0;
            while (bracket.Next() is { } pair && bouts++ < 50)
            {
                bracket.Lose(pair.Other);
            }

            check(bouts == fighters - 1 && bracket.Champion is not null, $"tournament: {fighters} fighters, {bouts} bouts");
            check(bracket.Places.Count == fighters && bracket.Places.Distinct().Count() == fighters, $"tournament: everybody of {fighters} has a place");
        }

        var leaving = new Bracket(["a", "b", "c"]);
        leaving.Next();
        leaving.Lose("c");
        leaving.Lose("a");
        check(leaving.Next() is null && leaving.Champion == "b", "tournament: whoever leaves is out");
        var hunt = new TownEvent { Gold = 100 };
        check(hunt.PrizeFor(0) == 100 && hunt.PrizeFor(1) == 50 && hunt.PrizeFor(2) == 25 && hunt.PrizeFor(3) == 0, "event: three prizes");
        var wanted = new Wanted { Hours = 10 };
        check(wanted.IsOpen(null) && !wanted.IsOpen(TimeSpan.FromHours(9)) && wanted.IsOpen(TimeSpan.FromHours(10)), "wanted: again after a time");
    }

    private static void CheckBody(Action<bool, string> check)
    {
        var life = new PlayerLife(new PlayerMemory(), new LifeRules());
        double rested = life.Rest;
        check(!life.Chill(59, Now) && !life.IsChilled && life.Rest == rested, "cold: a little cold does nothing");
        check(!life.Chill(1, Now) && life.IsChilled && life.Rest < rested, "cold: later strength returns more slowly");
        check(life.Chill(60, Now) && !life.Chill(60, Now), "cold: one freezes through once");
        life.Chill(-500, Now);
        check(life.Cold == 0 && life.Rest == rested, "cold: warmth helps");
        for (int second = 0; second < 3 * 3600; second++)
        {
            life.Live(1, Now);
        }

        check(life.IsTired, "sleep: three hours without a bed");
        life.Sleep();
        check(!life.IsTired, "sleep: a bed helps");
        var rules = new WeatherRules();
        var random = new Random(5);
        Rain?[] days = [.. Enumerable.Range(0, 1000).Select(_ => Rain.Draw(rules, random))];
        check(days.Count(day => day is not null) is > 280 and < 420, "weather: rain every third day or so");
        check(days.OfType<Rain>().All(day => day.From >= 0 && day.To <= 24 && day.To - day.From is >= 2 and <= 5), "weather: rain stays within a day");
        check(new Rain(5, 7).FallsAt(300) && !new Rain(5, 7).FallsAt(420), "weather: rain has hours");
    }

    /// <summary>Everything stands on the ground of the real world.</summary>
    private static void CheckWorld(BehaviorContent content, Action<bool, string> check)
    {
        LifeBook life = content.Life;
        HeightMap heights = HeightMap.Load(Path.Combine(AppContext.BaseDirectory, "Panel", "map", HeightMap.FileName));
        double GapAt(double x, double y, double z) => heights.LevelsAt((float)x, (float)z).Select(level => Math.Abs(level - y)).DefaultIfEmpty(9999).Min();

        IEnumerable<(string Name, double X, double Y, double Z)> places =
        [
            .. life.Spots.Select(spot => (spot.Key, (double)spot.Value.X, (double)spot.Value.Y, (double)spot.Value.Z)),
            .. life.Packs.Select(pack => (pack.Key, (double)pack.Value.X, (double)pack.Value.Y, (double)pack.Value.Z)),
            .. life.Gates.Select(gate => (gate.Key, (double)gate.Value.Back.X, (double)gate.Value.Back.Y, (double)gate.Value.Back.Z)),
            .. life.Patrols.SelectMany(patrol => patrol.Value.Posts.Select(post => ($"{patrol.Key} {post.Name}", (double)post.X, (double)post.Y, (double)post.Z))),
            .. life.Events.SelectMany(happening => happening.Value.Corners.Select(corner => (happening.Key, (double)corner.X, (double)corner.Y, (double)corner.Z))),
        ];
        foreach ((string name, double x, double y, double z) in places)
        {
            double gap = GapAt(x, y, z);
            bool isUnderground = heights.LevelsAt((float)x, (float)z).All(level => level > y + 300);
            check(gap <= 160 || isUnderground, $"world: {name} stands on the ground ({gap:0} cm: {string.Join(' ', heights.LevelsAt((float)x, (float)z))} / {y:0})");
        }

        foreach ((string id, Spot spot) in life.Spots.Where(spot => spot.Value.Treasure is { Pack.Length: > 0 }))
        {
            BeastPack pack = life.Packs[spot.Treasure!.Pack];
            double distance = Math.Sqrt(Math.Pow(pack.X - spot.X, 2) + Math.Pow(pack.Z - spot.Z, 2));
            check(distance < 2500, $"world: the guardians of {id} are near ({distance:0} cm)");
        }

        foreach (string house in life.Houses.Keys)
        {
            check(life.Spots.Values.Any(spot => spot.Kind == SpotKind.House && spot.House == house) && life.Spots.Values.Any(spot => spot.Kind == SpotKind.HouseChest && spot.House == house), $"world: {house} has a door and a chest");
        }
    }
}
