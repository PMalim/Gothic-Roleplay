using System.Text.Json.Nodes;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Persistence;
using GothicRoleplay.Storage;

/// <summary>The content of the world as rows: split and joined without loss, seeded from files, kept when edited.</summary>
static class StorageChecks
{
    private const string Crafting = "crafting.json";

    public static void Rows(string behaviors, Action<string, bool> check)
    {
        ContentSet files = ContentSet.FromDirectory(behaviors);
        ContentEntry[] rows = [.. ContentLayout.Split(files)];
        ContentSet joined = ContentLayout.Join(rows);
        foreach (string path in files.Paths)
        {
            JsonNode? before = JsonNode.Parse(files.Find(path)!, documentOptions: Json.DocumentOptions);
            JsonNode? after = JsonNode.Parse(joined.Find(path)!, documentOptions: Json.DocumentOptions);
            check($"Rows: {path} survives the split", before!.ToJsonString() == after!.ToJsonString());
        }

        check("Rows: one recipe is one row", rows.Count(row => row.Key.Path == Crafting && row.Key.Section == "recipes") >= 15);
        check("Rows: keys are unique", rows.DistinctBy(row => row.Key).Count() == rows.Length);
        Seeds(check);
    }

    private static void Seeds(Action<string, bool> check)
    {
        static ContentEntry[] Rows(string text) => [.. ContentLayout.Split("x.json", text)];
        ContentEntry[] first = Rows("""{ "a": { "one": { "v": 1 }, "two": { "v": 1 }, "three": { "v": 1 } } }""");
        SeedPlan start = ContentSeed.Plan(first, [], new Dictionary<EntryKey, string>());
        check("Seed: an empty database takes everything", start.Written.Count == 3 && start.Removed.Count == 0);

        // The administrator changed "one", removed "two" and added "own".
        ContentEntry[] database = Rows("""{ "a": { "one": { "v": 5 }, "three": { "v": 1 }, "own": { "v": 7 } } }""");
        check("Seed: the same files change nothing", ContentSeed.Plan(first, database, start.Seeds).IsEmpty);

        ContentEntry[] second = Rows("""{ "a": { "one": { "v": 2 }, "two": { "v": 2 }, "four": { "v": 1 } } }""");
        SeedPlan plan = ContentSeed.Plan(second, database, start.Seeds);
        check("Seed: only new things come in", plan.Written.Select(entry => entry.Key.Id).SequenceEqual(["four"]));
        check("Seed: only untouched things go away", plan.Removed.Select(key => key.Id).SequenceEqual(["three"]));
        check("Seed: the administrator's changes stay", plan.Kept.Select(key => key.Id).Order().SequenceEqual(["one", "two"]));
        string merged = ContentLayout.Join(ContentSeed.Apply(plan, database)).Find("x.json")!;
        check("Seed: the result", JsonNode.DeepEquals(JsonNode.Parse(merged), JsonNode.Parse("""{ "a": { "one": { "v": 5 }, "own": { "v": 7 }, "four": { "v": 1 } } }""")));
    }

    /// <param name="connection">A schema of its own.</param>
    public static async Task Database(string connection, string behaviors, string directory, Action<string, bool> check)
    {
        string files = Path.Combine(directory, "files");
        string copy = Path.Combine(directory, "copy");
        ContentSet.FromDirectory(behaviors).WriteTo(files);
        var log = new List<string>();
        DatabaseStorage Open() => new(new ContentRepository(connection), files, copy, set => BehaviorContent.Load(set), log.Add);
        int changes = 0;
        var store = new ContentStore(Open(), Path.Combine(directory, "backups"), set => { BehaviorContent.Load(set); return []; }, () => changes++);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        await store.Refresh();
        Console.WriteLine($"Content: first load into the database {watch.ElapsedMilliseconds} ms");
        BehaviorContent content = BehaviorContent.Load(store.Current);
        check("Content: the first start fills the database", content.Items.Recipes.Count >= 15 && content.Khorinis.Residents.Count > 100);

        SectionEntry stew = store.Entries(Crafting, "recipes").Single(entry => entry.Id == "RECIPE_STEW");
        JsonNode changed = stew.Json!.DeepClone();
        changed["seconds"] = 9;
        SavedFile saved = await store.SaveEntry(Crafting, "recipes", "RECIPE_STEW", "RECIPE_STEW", stew.Version, changed);
        check("Content: a recipe is changed", store.Entries(Crafting, "recipes").Single(entry => entry.Id == "RECIPE_STEW").Version == saved.Version && changes == 1);
        check("Content: an outdated recipe is refused", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", "RECIPE_STEW", "RECIPE_STEW", stew.Version, changed)) == 409);
        check("Content: a taken id is refused", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", "", "RECIPE_STEW", "", changed)) >= 400);
        check("Content: a recipe in use cannot disappear", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", "RECIPE_STEW", "RECIPE_STEW", saved.Version, null)) == 422);
        await store.SaveEntry(Crafting, "recipes", "", "stew-2", "", changed);

        // A deployment with new files: the changed recipe stays, the untouched one follows the files.
        string file = Path.Combine(files, Crafting);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"Gulasz\"", "\"Potrawka\"").Replace("\"Strzały\"", "\"Pęk strzał\""));
        watch.Restart();
        ContentSet again = await Open().Load();
        Console.WriteLine($"Content: next load from the database {watch.ElapsedMilliseconds} ms");
        content = BehaviorContent.Load(again);
        check("Content: the administrator's recipe wins", content.Items.Recipes["RECIPE_STEW"] is { Name: "Gulasz", Seconds: 9 });
        check("Content: an untouched recipe follows the files", content.Items.Recipes["RECIPE_ARROWS"].Name == "Pęk strzał");
        check("Content: an added recipe stays", content.Items.Recipes["stew-2"].Seconds == 9);
        check("Content: the order stays", content.Items.Recipes.Keys.First() == "RECIPE_HOT_STEEL");

        // Broken files must not reach the database.
        File.WriteAllText(file, File.ReadAllText(file).Replace("\"station\": \"STATION_SAW\"", "\"station\": \"nowhere\""));
        content = BehaviorContent.Load(await Open().Load());
        check("Content: broken files are ignored", content.Items.Recipes["RECIPE_ARROWS"].Station == "STATION_SAW" && log.Exists(line => line.Contains("nowhere")));

        ContentSet spare = Open().LoadCopy();
        check("Content: the copy on the disk is complete", BehaviorContent.Load(spare).Items.Recipes.Count == content.Items.Recipes.Count);

        await store.Save("npcs/nowy.json", "", _ => store.Current.Find("npcs/bau_5001_mirka.json")!.Replace("\"mirka-", "\"nowy-"));
        check("Content: a new person", BehaviorContent.Load(await Open().Load()).Npcs.Files.ContainsKey("nowy"));
        await store.Save("npcs/nowy.json", null, _ => null);
        check("Content: a removed person", !BehaviorContent.Load(await Open().Load()).Npcs.Files.ContainsKey("nowy"));
    }
}
