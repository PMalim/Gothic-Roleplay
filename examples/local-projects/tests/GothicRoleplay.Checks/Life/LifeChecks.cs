using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.Players;
using GothicRoleplay.Trading;

/// <summary>Everyday life: levels, pay, fines, hunger, rooms, horses, brotherhoods, chests and prices.</summary>
internal static class LifeChecks
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckLevels(check);
        CheckMoney(check);
        CheckBody(check);
        CheckProperty(check);
        CheckCompanies(check);
        CheckChests(check);
        CheckPrices(check);
        CheckWork(check);
        CheckContent(content, check);
        MobChecks.Run(content, check);
        CityChecks.Run(content, check);
        FaithChecks.Run(content, check);
        CityStoryChecks.Run(content, check);
    }

    private static PlayerLife Life() => new(new PlayerMemory(), new LifeRules());

    private static void CheckLevels(Action<bool, string> check)
    {
        PlayerLife life = Life();
        check(life.Level == 0 && life.Points == 0, "life: a new character has no level");
        check(life.Earn(499, Now) == 0 && life.Earn(1, Now) == 1, "life: the first level at 500");
        check(life.Points == 10, "life: a level gives learning points");
        check(life.Earn(1000, Now) == 1 && life.Level == 2, "life: the second level at 1500");
        life.Earn(int.MaxValue, Now);
        check(life.Level == 40 && life.Points == 400, "life: nobody goes above the highest level");
        life.ChangePoints(-1000, Now);
        check(life.Points == 0, "life: points never drop below zero");
    }

    private static void CheckMoney(Action<bool, string> check)
    {
        PlayerLife life = Life();
        life.AddWage("FAC_LOBART", 5, Now);
        check(life.WageIn("fac_lobart") == 5, "life: pay waits at the community");
        life.AddFine("FAC_LOBART", 10, Now);
        check(!life.AddWage("FAC_LOBART", 6, Now) && life.FineIn("FAC_LOBART") == 4 && life.WageIn("FAC_LOBART") == 5, "life: work pays off the fine first");
        check(life.AddWage("FAC_LOBART", 6, Now) && life.FineIn("FAC_LOBART") == 0 && life.WageIn("FAC_LOBART") == 7, "life: the rest of the pay stays after the fine");
        check(life.TakeWage("FAC_LOBART") == 7 && life.WageIn("FAC_LOBART") == 0, "life: pay is taken once");
        life.AddFine("FAC_LOBART", 5000, Now);
        check(life.FineIn("FAC_LOBART") == 1000, "life: a fine has a limit");
        life.SetFine("FAC_LOBART", 60, Now);
        life.AddFine("FAC_KHORINIS", 40, Now);
        check(life.Imprison(Now) == 200 && life.Fines.Count == 0, "life: all fines turn into time in the cell");
        check(!life.Serve(199, Now) && life.Sentence == 1 && life.Serve(1, Now) && life.Sentence == 0 && !life.Serve(1, Now), "life: the sentence ends once");
    }

    private static void CheckBody(Action<bool, string> check)
    {
        var memory = new PlayerMemory();
        var life = new PlayerLife(memory, new LifeRules());
        check(life.IsWellFed && life.Rest == 1.3, "life: a new character is well fed");
        life.Live(3600, Now);
        check(Math.Abs(life.Food - 45) < 0.1 && life.Rest == 1, "life: an hour takes 25 of food");
        for (int i = 0; i < 3600; i++)
        {
            life.Live(1, Now);
        }

        check(Math.Abs(life.Food - 20) < 1.5, $"life: single seconds count too ({life.Food})");
        life.Live(36000, Now);
        check(life.Food == 0 && life.IsHungry && life.IsTired && Math.Abs(life.Rest - (0.7 * 0.8)) < 0.001, "life: a hungry player rests more slowly");
        life.Eat(500, Now);
        check(life.Food == 100, "life: nobody eats more than enough");
        check(life.FallIll(PlayerLife.Wound, Now) && !life.FallIll(PlayerLife.Wound, Now) && life.IsIll, "life: one is wounded once");
        life.Sleep();
        life.Live(3599, Now);
        check(life.IsIll, "life: a wound lasts an hour");
        life.Live(1, Now);
        check(!life.IsIll, "life: a wound heals by itself");
        life.FallIll(PlayerLife.Fever, Now);
        life.Cure();
        check(!life.IsIll, "life: a healer cures");
        check(new HungerRules().ValueOf("ITFO_NEW") == 10 && new HungerRules().ValueOf("ITMI_GOLD") == 0, "life: only food is food");
    }

    private static void CheckProperty(Action<bool, string> check)
    {
        PlayerLife life = Life();
        check(life.RentedUntil("barn", Now) is null, "life: nothing is rented at first");
        life.Rent("barn", 72, Now);
        life.Rent("barn", 72, Now);
        check(life.RentedUntil("BARN", Now) == Now.AddHours(144), "life: paying again adds time");
        check(life.RentedUntil("barn", Now.AddHours(145)) is null, "life: the rent ends");
        check(life.Horse.Length == 0 && !life.IsHorseHungry(Now), "life: no horse, no hungry horse");
        life.TakeHorse("npc:horse", Now);
        check(life.Horse == "npc:horse" && !life.IsHorseHungry(Now.AddHours(23)) && life.IsHorseHungry(Now.AddHours(25)), "life: a horse gets hungry after a day");
        life.TakeHorse("npc:horse_grey", Now);
        check(life.Horse == "npc:horse_grey", "life: a player has one horse");
        life.LoseHorse();
        check(life.Horse.Length == 0, "life: a horse can be lost");
    }

    private static void CheckCompanies(Action<bool, string> check)
    {
        var rules = new CompanyRules { Members = 2 };
        var book = new CompanyBook();
        Company company = book.Found("Kret", "a", "Ala");
        check(book.Of("a") == company && company.RankOf("a") == CompanyRank.Leader && book.IsTaken("KRET"), "brotherhood: the founder leads");
        check(!book.Join(company.Id, "b", "Bob", rules), "brotherhood: nobody joins without an invitation");
        book.Invite(company, "b");
        book.Invite(company, "c");
        check(book.Join(company.Id, "b", "Bob", rules) && !book.Join(company.Id, "b", "Bob", rules), "brotherhood: an invited one joins once");
        check(!book.Join(company.Id, "c", "Cyr", rules), "brotherhood: there is a limit of members");
        check(company.MayRemove("a", "b") && !company.MayRemove("b", "a") && !company.MayRemove("a", "a") && !company.MayInvite("b"), "brotherhood: ranks decide");
        for (int i = 0; i < 100; i++)
        {
            company.AddReputation("FAC_LOBART", 8, rules);
        }

        check(company.SupportIn("FAC_LOBART") == 20 && company.SupportIn("FAC_AKIL") == 0, "brotherhood: a good name has a limit");
        check(!book.Leave(company, "a") && company.RankOf("b") == CompanyRank.Leader, "brotherhood: the lead passes on");
        check(book.Leave(company, "b") && book.All.Count == 0, "brotherhood: the last one closes it");
    }

    private static void CheckChests(Action<bool, string> check)
    {
        var chests = new ChestBook();
        check(chests.Change("a", "ITMI_GOLD", 5) == 5 && chests.Change("A", "itmi_gold", -2) == 3, "chest: things stay in it");
        check(chests.AmountOf("b", "ITMI_GOLD") == 0, "chest: every chest is separate");
        check(chests.Change("a", "ITMI_GOLD", -9) == 0 && chests.In("a").Count == 0, "chest: never less than nothing");
        for (int i = 0; i < ChestBook.Kinds; i++)
        {
            chests.Change("a", $"X{i}", 1);
        }

        check(!chests.HasRoom("a", "Y") && chests.HasRoom("a", "X1"), "chest: a full one takes only more of the same");
        check(ChestBook.Rented("Barn", "k") != ChestBook.Rented("Barn", "l"), "chest: every tenant has their own");
    }

    private static void CheckPrices(Action<bool, string> check)
    {
        check(MarketPrices.OfShelf(5, 5) == 1 && MarketPrices.OfShelf(0, 5) == 1.4, "prices: an empty shelf is dearer");
        check(MarketPrices.OfShelf(500, 5) == 0.8 && MarketPrices.OfShelf(9, 0) == 1, "prices: a pile is cheaper, but not without end");
        check(MarketPrices.OfSoil(50) == 1 && MarketPrices.OfSoil(100) == 0.75 && MarketPrices.OfSoil(0) == 1.3, "prices: soil");
        check(MarketPrices.IsFood("ITPL_BEET") && !MarketPrices.IsFood("ITMI_SAW"), "prices: only food depends on soil");
    }

    private static void CheckWork(Action<bool, string> check)
    {
        var site = new JobSite { Rounds = 2, RecoverMinutes = 1 };
        var stock = new JobStock();
        check(stock.TryUse(site, TimeSpan.Zero) && stock.TryUse(site, TimeSpan.Zero) && !stock.TryUse(site, TimeSpan.Zero), "work: a place gets used up");
        check(!stock.TryUse(site, TimeSpan.FromSeconds(59)) && stock.TryUse(site, TimeSpan.FromSeconds(61)), "work: a place recovers");
        check(stock.Left(site, TimeSpan.FromHours(9)) == 2, "work: a place is never more than full");
        var skin = new LootItem { Item = "X", Chance = 0.5, Fact = "skin" };
        check(skin.Falls(_ => true, 0.4) && !skin.Falls(_ => false, 0.4) && !skin.Falls(_ => true, 0.6), "loot: chance and knowledge");
        var pack = new BeastPack { Count = 2, Spread = 300 };
        check(pack.PlaceOf(0).DistanceTo(pack.PlaceOf(1)).Centimeters is > 590 and < 610, "pack: they do not stand in one place");
    }

    private static void CheckContent(BehaviorContent content, Action<bool, string> check)
    {
        LifeBook life = content.Life;
        check(life.Jobs.Count >= 4 && life.Raids.Count >= 1 && life.Spots.Values.Select(spot => spot.Kind).Distinct().Count() == Enum.GetValues<SpotKind>().Length, "life.json: work, raids and all kinds of places");
        check(life.PreyOf("npc:wolf_old", "WOLF")!.Experience > life.PreyOf("npc:wolf#2", "WOLF")!.Experience, "life.json: one character wins over its body");
        check(content.Missions.Fields["FIELD_LOBART_TURNIPS_01"] is { Owner: "FAC_LOBART", Work.Pay.Gold: > 0 }, "missions.json: Lobart pays for his field");
        foreach (BeastPack pack in life.Packs.Values.Where(pack => pack.Community.Length == 0))
        {
            check(Math.Sqrt(Math.Pow(pack.X - 13500, 2) + Math.Pow(pack.Z + 16500, 2)) > 5500, $"life.json: {pack.Who} keeps away from Lobart's houses");
        }
    }
}
