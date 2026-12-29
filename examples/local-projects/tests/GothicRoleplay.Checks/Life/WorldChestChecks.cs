using GothicOnline;
using GothicRoleplay.Building;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.WorldData;

/// <summary>Chests of the world: whose they are, what is in them, when they are locked and full again.</summary>
internal static class WorldChestChecks
{
    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckContents(check);
        CheckBook(check);
        CheckKeeper(check);
        CheckWorld(content, check);
    }

    private static void CheckContents(Action<bool, string> check)
    {
        Dictionary<string, int> items = ChestContents.Read(" ITMI_GOLD:50;ITPO_HEALTH_01,ITMI_GOLD:5, ITFO_FISH:3,ITKE_LOCKPICK:2");
        check(items.Count == 4 && items["ITMI_GOLD"] == 55 && items["ITPO_HEALTH_01"] == 1 && items["ITFO_FISH"] == 3, "chest of the game: things and amounts");
        check(items["ITKE_LOCKPICK"] == 2, "chest of the game: lock picks stay");
        check(ChestContents.Read("ITKE_RICHTER,ITMI_BLOODCUP_MIS,ITPO_PERM_DEX,ITRI_MANA_01").Count == 0, "chest of the game: nothing that is one of a kind");
        check(ChestContents.Read("").Count == 0, "chest of the game: an empty one");
    }

    private static void CheckBook(Action<bool, string> check)
    {
        var life = new LifeBook();
        life.Spots["SPOT_A"] = new Spot { Kind = SpotKind.Treasure, Title = "A", X = 1000, Treasure = new Treasure { Pins = 2 } };
        life.Spots["SPOT_ROOM"] = new Spot { Kind = SpotKind.Chest, Title = "Room", X = 2000 };
        life.Spots["SPOT_BOARD"] = new Spot { Kind = SpotKind.Board, Title = "Board", X = 3000 };
        var chests = new ChestMap
        {
            Chests =
            [
                new WorldChest { X = 1010, Pins = 5 },
                new WorldChest { X = 2010 },
                new WorldChest { X = 3010, Pins = 3, Items = { ["ITMI_GOLD"] = 5, ["ITMI_UNKNOWN"] = 1 } },
            ],
        };
        var built = new BuiltBook();
        var book = new StoreBook(life, chests, built, place => place.X > 2500 ? "FAC_LOBART" : "", item => item == "ITMI_GOLD");
        check(book.All.Count() == 2, "stores: a chest described in life.json is not there twice");
        check(book.At(new Position(1010, 0, 0)) is { Id: "SPOT_A", Pins: 2 }, "stores: life.json decides about its chest");
        check(book.SpotAt(new Position(2010, 0, 0)) == "SPOT_ROOM" && book.At(new Position(2010, 0, 0)) is null, "stores: a chest of a tenant stays theirs");
        Store farm = book.At(new Position(3010, 0, 0))!;
        check(book.SpotAt(farm.Place) is null, "stores: a board is not a chest");
        check(farm is { Id: "world/3010/0/0", Owner: "FAC_LOBART", Pins: 3 } && farm.Contents.Loot is [{ Item: "ITMI_GOLD", Amount: 5 }], "stores: the owner of the land, the lock and known things");
        check(book.At(new Position(3010, 400, 0)) is null, "stores: not the one a floor below");

        built.Things["chest-1"] = new BuiltThing { Kind = BuiltKind.Mob, Model = "CHESTBIG_NW_RICH_OPEN.MDS", X = 5000 };
        built.Things["bench-1"] = new BuiltThing { Kind = BuiltKind.Mob, Model = "BENCH_1_NC.ASC", X = 6000 };
        check(book.At(new Position(5000, 0, 0)) is { Id: "built/chest-1", Pins: 0, Owner: "FAC_LOBART" } && book.At(new Position(6000, 0, 0)) is null, "stores: a chest from the editor works at once");
    }

    private static void CheckKeeper(Action<bool, string> check)
    {
        var chests = new ChestBook();
        var keeper = new StoreKeeper(chests);
        var store = new Store("a", "", default, 250, new Treasure
        {
            Pins = 2,
            RefillMinutes = 60,
            Loot = [new LootItem { Item = "ITMI_GOLD", Amount = 5 }, new LootItem { Item = "ITFO_FISH", Chance = 0.2 }],
        });
        string chest = ChestBook.Store("a");
        chests.Change(chest, "ITMI_GOLD", 2);
        chests.Change(chest, "ITFO_BREAD", 1);
        check(keeper.Refill(store, TimeSpan.Zero, () => 0.5) is [("ITMI_GOLD", 5)], "store: gets only what is missing");
        check(chests.AmountOf(chest, "ITFO_BREAD") == 1, "store: things of players stay");
        check(keeper.IsLocked(store) && keeper.Open(store) && !keeper.IsLocked(store) && !keeper.Open(store), "store: an open lock stays open, experience comes once");
        chests.Change(chest, "ITMI_GOLD", -5);
        check(keeper.Refill(store, TimeSpan.FromMinutes(59), () => 0).Count == 0 && !keeper.IsLocked(store), "store: empty until its time");
        check(keeper.Refill(store, TimeSpan.FromMinutes(60), () => 0).Count == 2 && keeper.IsLocked(store), "store: full and locked again");
        LockWork work = keeper.LockOf(store, new Random(1));
        check(work.Pins == 2 && keeper.LockOf(store, new Random(2)) == work, "store: the lock keeps its order");

        chests.Change(chest, "ITMI_GOLD", 100);
        keeper.Refill(store, TimeSpan.FromHours(9), () => 0);
        check(chests.AmountOf(chest, "ITMI_GOLD") == 105, "store: gold left by players is not taken away");
    }

    private static void CheckWorld(BehaviorContent content, Action<bool, string> check)
    {
        Store[] stores = [.. content.Stores.All];
        check(stores.Length > 140 && stores.Select(store => store.Id).Distinct().Count() == stores.Length, $"stores of the world: {stores.Length}, every one with its own id");
        foreach (string community in new[] { "FAC_KHORINIS", "FAC_LOBART", "FAC_ONAR", "FAC_MONASTERY", "FAC_TAVERN", "FAC_BENGAR", "FAC_SEKOB", "FAC_AKIL" })
        {
            int count = stores.Count(store => store.Owner == community);
            Console.WriteLine($"  chests of {community}: {count}");
            check(count > 0 || community == "FAC_BENGAR", $"stores of the world: {community} has a storage");
        }

        check(stores.Count(store => store.Owner.Length == 0) > 20, "stores of the world: some are nobody's");
        check(stores.All(store => store.Contents.Loot.All(item => content.Catalog.Items.Contains(item.Item))), "stores of the world: only things of the game");
    }
}
