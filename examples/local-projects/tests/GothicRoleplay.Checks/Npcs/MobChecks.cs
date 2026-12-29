using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay;
using GothicRoleplay.Characters;
using GothicRoleplay.Editor.Mobs;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.Definitions;
using GothicRoleplay.WorldData;

/// <summary>The mob tool of the editor: kinds, fight schemes and groups in life.json.</summary>
internal static class MobChecks
{
    private const string LifeFile = """
        {
          // The author's remark.
          "packs": {
            "wilki": { "who": "npc:wolf", "count": 2, "x": 1, "y": 2, "z": 3 } // near the mine
          },
          "raids": {}
        }
        """;

    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckCatalog(content, check);
        CheckFit(content, check);
        CheckFile(check);
    }

    private static void CheckCatalog(BehaviorContent content, Action<bool, string> check)
    {
        JsonObject catalog = MobCatalog.Build(content);
        string[] kinds = [.. catalog["kinds"]!.AsArray().Select(kind => kind!["id"]!.GetValue<string>())];
        check(kinds.Contains("npc:wolf") && kinds.Contains("npc:troll") && kinds.Length >= 20, "mobs: many kinds to choose from");
        check(!kinds.Any(kind => kind.Contains("horse")) && !kinds.Contains("npc:bdt_5001_bandit"), "mobs: neither horses nor people");
        check(catalog["schemes"]!.AsArray().Count == 5, "mobs: five fight schemes");
        foreach (Resident kind in content.Khorinis.Residents.Where(resident => resident.IsBeast && resident.Behaviors.Exists(behavior => behavior.Block?.StartsWith("mob-") == true)))
        {
            check(content.Life.PreyOf(kind.Key, kind.Instance) is { Experience: > 0 }, $"mobs: {kind.Key} gives experience");
        }
    }

    private static void CheckFit(BehaviorContent content, Action<bool, string> check)
    {
        Resident wolf = content.Khorinis.Find("npc:wolf")!;
        Resident same = new BeastPack { Who = wolf.Key }.Fit(wolf, content.Blocks);
        check(same == wolf, "mobs: without changes the kind stays as it is");
        Resident strong = new BeastPack { Who = wolf.Key, Name = "Szary", Health = 500, Strength = 80, Scheme = "NPC_AI_MOB_AGGRESSIVE" }.Fit(wolf, content.Blocks);
        check(strong is { Name: "Szary", Health: 500, Strength: 80, Behaviors: [{ Block: "NPC_AI_MOB_AGGRESSIVE", With: null }] }, "mobs: own name, health, strength and scheme");
        Resident fly = new BeastPack { Scheme = "NPC_AI_MOB_PEACEFUL" }.Fit(content.Khorinis.Find("npc:bloodfly")!, content.Blocks);
        check(fly.Behaviors[0].With!["idle"][0].GetString() == "T_WARN", "mobs: another scheme keeps the idle animations of the body");
    }

    private static void CheckFile(Action<bool, string> check)
    {
        var pack = new BeastPack { Who = "npc:troll", X = 10, Y = 20, Z = -30, RespawnMinutes = 1.5 };
        string added = PackFile.Write(LifeFile, "troll-1", pack);
        LifeBook book = JsonSerializer.Deserialize<LifeBook>(added, Json.Options)!;
        check(book.Packs["troll-1"] == pack && book.Packs.Count == 2, "mobs: a group comes back from the file the same");
        check(added.Contains("The author's remark") && added.Contains("near the mine"), "mobs: remarks in the file stay");
        check(!added.Contains("scheme") && !added.Contains("strength"), "mobs: only what was chosen gets written");
        string removed = PackFile.Write(PackFile.Write(added, "wilki", null), "troll-1", null);
        check(JsonSerializer.Deserialize<LifeBook>(removed, Json.Options)!.Packs.Count == 0, "mobs: the last group can be removed");
        check(PackFile.Write(null, "wolf-1", pack).Contains("wolf-1"), "mobs: works without a file");
        check(PackFile.FreeId("npc:wolf", id => id is "wolf-1" or "wolf-2") == "wolf-3", "mobs: a free id");
    }
}
