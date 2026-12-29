using GothicRoleplay.Life;
using GothicRoleplay.Persistence;
using GothicRoleplay.Persistence.Life;

/// <summary>Chests, notices, letters and brotherhoods written to a real database and read back.</summary>
internal static class LifeStoreChecks
{
    public static async Task Run(PlayerStore store, Action<bool, string> check)
    {
        DateTimeOffset now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);
        store.SaveChest("room:barn:a", "itfo_bread", 3);
        store.SaveChest("room:barn:a", "ITFO_BREAD", 5);
        store.SaveChest("room:barn:a", "ITMI_GOLD", 7);
        store.SaveChest("room:barn:a", "ITMI_GOLD", 0);
        var notice = new Notice(1, "a", "Ala", "Wilki", "Trzy sztuki", 50, "", "", now);
        store.SaveNotice(notice);
        store.SaveNotice(notice with { TakerKey = "b", Taker = "Bob" });
        store.SaveNotice(notice with { Id = 2 });
        store.DeleteNotice(2);
        var letter = new Letter(1, "b", "Ala", "Witaj", 20, now);
        store.SaveLetter(letter);
        store.SaveLetter(letter with { Gold = 0 });
        var book = new CompanyBook();
        Company company = book.Found("Kret", "a", "Ala");
        company.SetReputation("FAC_LOBART", 3.5);
        store.SaveCompany(company);
        company.Add(new CompanyMember("b", "Bob", CompanyRank.Member));
        store.SaveCompany(company);

        var lease = new Lease(LeaseBook.OfHouse("HOUSE_A"), "a", "Ala", now);
        store.SaveLease(lease);
        store.SaveLease(lease with { Until = now.AddDays(7) });
        store.SaveLease(lease with { Place = LeaseBook.OfStall("SPOT_A") });
        store.DeleteLease(LeaseBook.OfStall("SPOT_A"));
        store.SaveGoodPrice("a", "itfo_bread", 7);
        store.SaveGoodPrice("a", "ITFO_BREAD", 9);

        SavedLife saved = await store.LoadLife();
        check(saved.Leases is [{ OwnerKey: "a", Owner: "Ala" } house] && house.Until == now.AddDays(7) && house.Place == lease.Place, "life in the database: a house");
        check(saved.Prices is [("a", "ITFO_BREAD", 9)], "life in the database: prices of a stall");
        check(saved.Chests is [(_, "ITFO_BREAD", 5)], "life in the database: a chest");
        check(saved.Notices is [{ Id: 1, Taker: "Bob", Reward: 50, Text: "Trzy sztuki" } kept] && kept.CreatedAt == now, "life in the database: a notice");
        check(saved.Letters is [{ From: "Ala", Gold: 0, ToKey: "b", Text: "Witaj" }], "life in the database: a letter");
        check(saved.Companies is [{ Name: "Kret", Members.Count: 2 } own] && own.RankOf("a") == CompanyRank.Leader && own.Reputation["FAC_LOBART"] == 3.5, "life in the database: a brotherhood");

        store.SaveChest(ChestBook.Common(company.Id), "ITMI_GOLD", 5);
        store.DeleteCompany(company.Id, ChestBook.Common(company.Id));
        store.DeleteLetter(1);
        saved = await store.LoadLife();
        check(saved.Companies.Count == 0 && saved.Letters.Count == 0 && saved.Chests.Count == 1, "life in the database: a closed brotherhood takes its chest along");
    }
}
