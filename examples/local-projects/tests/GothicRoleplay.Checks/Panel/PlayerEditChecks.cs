using GothicRoleplay.Relations;
using System.Collections.Specialized;
using System.Text.Json;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Panel.Players;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;

/// <summary>The diary of a character and its changes from the panel.</summary>
static class PlayerEditChecks
{
    private static readonly NpcIdentity Vino = new("raker:vino", "Vino", "Parobek", "FAC_LOBART", "FAC_LOBART");

    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Causes(content, check);
        Edits(content, check);
    }

    private static void Causes(BehaviorContent content, Action<string, bool> check)
    {
        var causes = new DiaryCauses();
        EditedPlayer edited = EditedPlayer.From(Record("diary"), causes);
        PlayerCharacter character = edited.Character;
        check("Diary: loading is not a change", character.Diary.Take().Count == 0);

        using (causes.Begin("dialogue", "help"))
        {
            edited.Items.Add("itfo_apple", 2);
            using (causes.Begin("mission", "first"))
            {
                edited.Items.Add("ItFo_Apple", 3);
            }

            edited.Items.Add("ItFo_Apple", 1);
            edited.Items.TryTake("ItFo_Apple", 1);
        }

        IReadOnlyList<DiaryEntry> items = character.Diary.Take();
        check("Diary: the innermost cause counts, the same are joined", items.Count == 3
            && items[0] is { Source: "dialogue", Detail: "help", Change: 3, Subject: "ITFO_APPLE" }
            && items[1] is { Source: "mission", Change: 3 }
            && items[2] is { Source: "dialogue", Change: -1, Result: 10 });
        check("Diary: taken once, the cause is over", character.Diary.Take().Count == 0 && !causes.Current.IsKnown);

        character.Relations.Hit(Vino, content.Settings);
        IReadOnlyList<DiaryEntry> blows = character.Diary.Take();
        check("Diary: a blow explains itself", blows.Any(entry => entry is { Kind: DiaryKinds.Affinity, Subject: "raker:vino", Source: "hit", Change: < 0 })
            && blows.All(entry => entry.Source == "hit"));

        character.Relations.Recover(24 * 60, content.Settings.Relations);
        check("Diary: time heals without a word", character.Diary.Take().Count == 0 && character.Relations.AffinityOf("raker:vino") == 0);

        character.Memory.Remember("life:food", 40, DateTimeOffset.UtcNow);
        character.Memory.Remember("life:fine/FAC_LOBART", 25, DateTimeOffset.UtcNow);
        character.Memory.Remember("knows", 0, DateTimeOffset.UtcNow);
        check("Diary: hunger is silent, a fine has its own name", character.Diary.Take() is [{ Kind: "fine", Subject: "FAC_LOBART", Result: 25 }]);
    }

    private static void Edits(BehaviorContent content, Action<string, bool> check)
    {
        var causes = new DiaryCauses();
        PlayerRecord record = Record("edit");
        EditedPlayer edited = EditedPlayer.From(record, causes);
        PlayerCharacter character = edited.Character;
        var changes = new PlayerChanges(content, key => key == Vino.Key ? Vino : null, item => item);
        string community = content.Settings.Communities.Keys.First();
        string mission = content.Missions.Missions.Keys.First();
        string recipe = content.Items.Recipes.Keys.First();
        string guild = content.Settings.Guilds.Keys.First(id => id != record.Guild);
        void Do(string act, object body) => changes.Apply(edited, Request(act, body));
        bool Refuses(string act, object body) => PanelChecks.Throws<PanelException>(() => Do(act, body));

        using (causes.Begin("panel"))
        {
            Do("item", new { item = "ITFO_APPLE", value = 0 });
            Do("item", new { item = "itfo_beer", value = 4 });
            Do("reputation", new { community, value = 250 });
            Do("vendetta", new { community, isOn = true });
            Do("affinity", new { npc = Vino.Key, value = 30 });
            Do("startMission", new { mission });
            Do("finishMission", new { mission });
            Do("learn", new { recipe });
            Do("attribute", new { attribute = "Strength", value = 12 });
            Do("attribute", new { attribute = "Strength", value = 7 });
            Do("guild", new { guild });
            Do("experience", new { value = content.Life.Rules.Levels.ExperienceFor(3) });
            Do("wage", new { community, value = 50 });
            Do("fine", new { community, value = 20 });
            Do("fact", new { fact = "test:fact", value = 3 });
        }

        var life = new PlayerLife(character.Memory, content.Life.Rules);
        check("Panel, player: gear is known", character.Gear["belt"] == "ITFO_APPLE");
        check("Panel, player: items", edited.Items.AmountOf("ITFO_APPLE") == 0 && edited.Items.AmountOf("ITFO_BEER") == 4);
        check("Panel, player: relations", character.Relations.ReputationIn(community) == 100 && character.Relations.HasVendetta(community) && character.Relations.AffinityOf(Vino.Key) == 30);
        check("Panel, player: missions and recipes", character.Missions.Save()[mission] && character.Recipes.Contains(recipe));
        check("Panel, player: attribute is set, not added", character.Raised[PlayerAttribute.Strength] == 7);
        check("Panel, player: everyday life", life.Level == 3 && life.WageIn(community) == 50 && life.FineIn(community) == 20);
        check("Panel, player: refusals", Refuses("item", new { item = "NOTHING_LIKE_THIS", value = 1 }) && Refuses("affinity", new { npc = "nobody", value = 1 })
            && Refuses("guild", new { guild = "nothing" }) && Refuses("horse", new { npc = "nobody" }) && Refuses("nothing", new { }));

        PlayerRecord saved = edited.Save(record);
        check("Panel, player: saved record", saved.IsAway && saved.Guild == guild && saved.X == record.X && saved.AccountId == record.AccountId
            && saved.Inventory!.Items.Count == 1 && saved.Inventory.Gear.Count == 0 && saved.Memory.Any(entry => entry.Fact == "test:fact"));
        check("Panel, player: every change is signed", saved.Diary.Count > 12 && saved.Diary.All(entry => entry.Source == "panel"));

        EditedPlayer fresh = EditedPlayer.From(record with { Inventory = null }, causes);
        check("Panel, player: the first things are not lost", PanelChecks.Throws<PanelException>(() => changes.Apply(fresh, Request("item", new { item = "ITFO_BEER", value = 1 })))
            && fresh.Save(record with { Inventory = null }).Inventory is null);
    }

    public static async Task Database(PlayerStore store, Action<string, bool> check)
    {
        var causes = new DiaryCauses();
        PlayerRecord record = Record("diary-db");
        check("Diary, database: a new character", await store.SaveNow(record));
        DateTimeOffset seen = (await store.Search(record.Nickname)).Single(known => known.Key == record.Key).LastSeenAt;

        EditedPlayer edited = EditedPlayer.From((await store.Load(record.Key))!, causes);
        using (causes.Begin("market", "hilda"))
        {
            edited.Items.Add("ITFO_BEER", 5);
        }

        edited.Items.TryTake("ITFO_BEER", 2);
        edited.Character.Relations.SetReputation("FAC_LOBART", 9);
        check("Diary, database: saved", await store.SaveNow(edited.Save((await store.Load(record.Key))!)));

        IReadOnlyList<SavedDiaryEntry> all = await store.ReadDiary(new DiaryQuery(record.Key, [], "", 0));
        check("Diary, database: the newest first", all.Count == 3 && all[0].Id > all[2].Id && all[2] is { Kind: "item", Source: "market", Detail: "hilda", Change: 5, Result: 5 });
        check("Diary, database: filters", (await store.ReadDiary(new DiaryQuery(record.Key, ["reputation"], "", 0))).Single().Result == 9
            && (await store.ReadDiary(new DiaryQuery(record.Key, [], "ITFO_BEER", 0))).Count == 2
            && (await store.ReadDiary(new DiaryQuery(record.Key, [], "", all[1].Id))).Count == 1
            && (await store.ReadDiary(new DiaryQuery("nobody", [], "", 0))).Count == 0);
        IReadOnlyList<ItemOrigin> origins = await store.ReadItemOrigins(record.Key);
        check("Diary, database: where items come from", origins.Count == 2 && origins.Single(origin => origin.Source == "market") is { Item: "ITFO_BEER", Gained: 5, Lost: 0 }
            && origins.Single(origin => origin.Source == "") is { Gained: 0, Lost: 2 });
        PlayerRecord changed = (await store.Load(record.Key))!;
        check("Diary, database: a change from the panel is not a visit", changed.Communities["FAC_LOBART"] == 9 && changed.Inventory!.Items["ITFO_BEER"] == 3
            && (await store.Search(record.Nickname)).Single(known => known.Key == record.Key).LastSeenAt == seen);
    }

    private static PlayerRecord Record(string key) => new()
    {
        Key = key,
        Nickname = "Edited " + key,
        Guild = "farmer",
        World = "W",
        X = 5,
        Inventory = new PlayerInventory(new Dictionary<string, int> { ["ITFO_APPLE"] = 5 }, new Dictionary<string, string> { ["belt"] = "ITFO_APPLE" }),
    };

    private static PanelRequest Request(string act, object body)
    {
        var values = JsonSerializer.SerializeToNode(body)!.AsObject();
        values["act"] = act;
        return new PanelRequest(new NameValueCollection(), JsonSerializer.SerializeToElement(values), "test", CancellationToken.None);
    }
}
