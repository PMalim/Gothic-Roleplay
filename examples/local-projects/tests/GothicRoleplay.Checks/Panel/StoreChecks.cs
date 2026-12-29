using System.Text.Json.Nodes;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;
using GothicRoleplay.WorldData.Relief;

/// <summary>Saving the content of the world: checked first, never over somebody else's change.</summary>
static class StoreChecks
{
    private const string Mirka = "npcs/bau_5001_mirka.json";

    public static async Task Run(string behaviors, string directory, BehaviorContent content, Action<string, bool> check)
    {
        string copy = Path.Combine(directory, "behaviors");
        foreach (string source in Directory.EnumerateFiles(behaviors, "*.json", SearchOption.AllDirectories))
        {
            string target = Path.Combine(copy, Path.GetRelativePath(behaviors, source));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target);
        }

        string backups = Path.Combine(directory, "backups");
        var store = new ContentStore(new FileStorage(copy), backups, set => { BehaviorContent.Load(set); return []; }, () => { });
        await store.Refresh();
        ContentFile before = store.Find(Mirka)!;
        SavedFile saved = await store.Save(Mirka, before.Version, text => text!.Replace("\"Zielarka\"", "\"Uzdrowicielka\""));
        check("Store: a change is written", store.Find(Mirka)!.Text.Contains("Uzdrowicielka") && store.Find(Mirka)!.Version == saved.Version);
        check("Store: the old version is kept", Directory.GetFiles(backups).Length == 1 && File.ReadAllText(Directory.GetFiles(backups)[0]) == before.Text);
        check("Store: an outdated version is refused", await PanelChecks.StatusOf(() => store.Save(Mirka, before.Version, _ => "{}")) == 409);
        check("Store: a broken file is refused", await PanelChecks.StatusOf(() => store.Save(Mirka, saved.Version, _ => "{ \"name\": ")) == 422);
        check("Store: a wrong dialogue is refused", await PanelChecks.StatusOf(() => store.Save("dialogues.json", null, text => text!.Replace("\"after\": [\"DIA_MIRKA_HELP\"]", "\"after\": [\"nie-ma\"]"))) == 422);
        check("Store: refused text is not written", store.Find(Mirka)!.Version == saved.Version);
        check("Store: generated files are read-only", await PanelChecks.StatusOf(() => store.Save("khorinis.json", "", _ => "{}")) == 400);
        foreach (string path in new[] { "../settings.json", "npcs/../../x.json", "C:/x.json", "npcs\\x.json", "x.exe", "/x.json", "" })
        {
            check($"Store: the path '{path}' is refused", PanelChecks.Throws<GothicRoleplay.Panel.Http.PanelException>(() => store.Find(path)));
        }

        await Residents(store, copy, content, check);
        Heights(behaviors, content, check);
    }

    private static async Task Residents(ContentStore store, string copy, BehaviorContent content, Action<string, bool> check)
    {
        Resident lobart = content.Khorinis.Residents.First(resident => resident.Key == "bau_950_lobart");
        JsonObject original = ResidentSheet.Write(lobart);
        JsonObject wanted = original.DeepClone().AsObject();
        check("Resident: no change gives no edit", ResidentSheet.Difference(original, wanted).Count == 0);
        wanted["name"] = "Lobart Stary";
        wanted["day"]![0]!["x"] = 12345;
        JsonObject edit = ResidentSheet.Difference(original, wanted);
        check("Resident: only changed fields are saved", edit.Select(field => field.Key).Order().SequenceEqual(["day", "name"]));
        await store.Save(ResidentEdits.FileName, store.Find(ResidentEdits.FileName)?.Version ?? "", _ => new JsonObject { [lobart.Key] = edit }.ToJsonString());
        Resident changed = BehaviorContent.Load(copy).Khorinis.Residents.First(resident => resident.Key == lobart.Key);
        check("Resident: the edit is loaded", changed.Name == "Lobart Stary" && changed.Day[0].X == 12345 && changed.Health == lobart.Health && changed.Day.Count == lobart.Day.Count);
        check("Resident: the sheet reads back the same", JsonNode.DeepEquals(ResidentSheet.Write(changed), wanted));
    }

    /// <summary>People of the original game stand on something the panel's map knows about.</summary>
    private static void Heights(string behaviors, BehaviorContent content, Action<string, bool> check)
    {
        HeightMap map = HeightMap.Load(Path.Combine(behaviors, "../Panel/map", HeightMap.FileName));
        ResidentTask[] places = [.. content.Khorinis.Residents.SelectMany(resident => resident.Day)];
        int known = places.Count(place => map.LevelsAt(place.X, place.Z).Any(level => Math.Abs(level - place.Y) < 200));
        Console.WriteLine($"Map: {known} of {places.Length} places of residents are on a known level");
        check("Map: heights agree with the residents", known > places.Length * 0.9);
        check("Map: nothing outside", map.LevelsAt(1e9f, 0).Count == 0);
    }
}
