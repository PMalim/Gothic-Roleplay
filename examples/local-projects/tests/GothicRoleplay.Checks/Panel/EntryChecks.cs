using System.Text.Json.Nodes;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Storage;

/// <summary>Single things changed from the panel: a mission, a recipe, a guild, a whole section.</summary>
static class EntryChecks
{
    private const string Crafting = "crafting.json";

    public static async Task Run(string behaviors, string directory, BehaviorContent content, Action<string, bool> check)
    {
        string copy = Path.Combine(directory, "entries");
        ContentSet.FromDirectory(behaviors).WriteTo(copy);
        var store = new ContentStore(new FileStorage(copy), Path.Combine(directory, "entry-backups"), set => { BehaviorContent.Load(set); return []; }, () => { });
        await store.Refresh();
        await Things(store, check);
        await Sections(store, check);
        check("Facts: found in missions and dialogues", FactFinder.In(content.Source).Count > 0);
        check("Facts: only names, no whole sentences", FactFinder.In(content.Source).All(fact => fact.Length is > 0 and < 60));
        string schema = NpcSchema.Build(typeof(Settings), typeof(GothicRoleplay.Missions.MissionDefinition), typeof(GothicRoleplay.Missions.ItemField), typeof(GothicRoleplay.Dialogues.DialogueDefinition)).ToJsonString();
        check("Schema: the shapes from the forms are described", new[] { "MissionDefinition", "ItemField", "DialogueDefinition", "Settings" }.All(type => schema.Contains($"\"{type}\":", StringComparison.Ordinal)));
    }

    private static async Task Things(ContentStore store, Action<string, bool> check)
    {
        IReadOnlyList<SectionEntry> recipes = store.Entries(Crafting, "recipes");
        SectionEntry first = recipes[0];
        JsonNode changed = first.Json!.DeepClone();
        changed["seconds"] = 77;
        SavedFile saved = await store.SaveEntry(Crafting, "recipes", first.Id, first.Id, first.Version, changed);
        SectionEntry after = store.Entries(Crafting, "recipes").Single(entry => entry.Id == first.Id);
        check("Entry: a recipe is changed", (int)after.Json!["seconds"]! == 77 && after.Version == saved.Version);
        check("Entry: the others stay", store.Entries(Crafting, "recipes").Count == recipes.Count && store.Entries(Crafting, "recipes")[1].Version == recipes[1].Version);
        check("Entry: an old version is refused", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", first.Id, first.Id, first.Version, changed)) == 409);

        saved = await store.SaveEntry(Crafting, "recipes", "", "nowy-przepis", "", changed);
        check("Entry: a new recipe is added", store.Entries(Crafting, "recipes").Count == recipes.Count + 1);
        check("Entry: a taken id is refused", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", "", first.Id, "", changed)) == 400);
        saved = await store.SaveEntry(Crafting, "recipes", "nowy-przepis", "inny-przepis", saved.Version, changed);
        check("Entry: a recipe gets another id", store.Entries(Crafting, "recipes")[^1].Id == "inny-przepis");
        await store.SaveEntry(Crafting, "recipes", "inny-przepis", "inny-przepis", saved.Version, null);
        check("Entry: a recipe is removed", store.Entries(Crafting, "recipes").Count == recipes.Count);

        changed["station"] = "nie-ma-takiego";
        check("Entry: a wrong recipe is refused", await PanelChecks.StatusOf(() => store.SaveEntry(Crafting, "recipes", first.Id, first.Id, after.Version, changed)) == 422);

        SectionEntry place = store.Entries("places.json", "places")[0];
        JsonNode moved = place.Json!.DeepClone();
        moved["slots"] = 9;
        await store.SaveEntry("places.json", "places", place.Id, place.Id, place.Version, moved);
        SectionEntry placed = store.Entries("places.json", "places")[0];
        check("Entry: a thing from a list keeps its place", placed.Id == place.Id && (int)placed.Json!["slots"]! == 9);
    }

    private static async Task Sections(ContentStore store, Action<string, bool> check)
    {
        SectionEntry trade = store.Entries("settings.json", "trade").Single();
        JsonNode dear = trade.Json!.DeepClone();
        dear["friendBuy"] = 5;
        await store.SaveEntry("settings.json", "trade", "", "", trade.Version, dear);
        check("Section: trade is changed", (int)store.Entries("settings.json", "trade").Single().Json!["friendBuy"]! == 5);

        check("Section: every dialogue is a thing of its own", store.Entries("dialogues.json", "dialogues") is { Count: > 50 } all && all.Any(entry => entry.Id == "DIA_LOBART_WHO_ARE_YOU"));

        check("Section: groups are one value", store.Entries("groups.json", "groups") is [{ Id: "", Json: JsonArray }]);
        SectionEntry whole = store.Entries("settings.json", "").Single();
        JsonNode settings = whole.Json!.DeepClone();
        settings["nightFrom"] = "21:00";
        await store.SaveEntry("settings.json", "", "", "", whole.Version, settings);
        check("Section: the whole file is changed", (string?)store.Entries("settings.json", "").Single().Json!["nightFrom"] == "21:00");
        check("Section: the rest of the file stays", (int)store.Entries("settings.json", "trade").Single().Json!["friendBuy"]! == 5);
    }
}
