using System.Text.Json;
using System.Text.Json.Nodes;
using GothicOnline;
using GothicOnline.Api;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

/// <summary>Routines made of steps: which object, item or pose, for how long and where.</summary>
static class DayChecks
{
    private const float NearObject = 1000;

    public static void Run(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        Trees(content, registry, check);
        Shipped(content, check);
        Mistakes(check);
        Upgrade(check);
    }

    private static List<DayStep> Read(string json) => JsonSerializer.Deserialize<List<DayStep>>(json, Json.Options)!;

    private static void Trees(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        List<DayStep> steps = Read("""
            [
              { "mob": "STOVE", "seconds": [40, 70], "otherwise": "S_WASH" },
              { "chat": true, "chance": 30, "at": { "x": 500, "y": 0, "z": 0 } },
              { "animation": ["T_PLUNDER"], "seconds": [4] },
              { "item": "ITMI_BROOM", "state": 2 },
              { "wander": 3 }, { "say": ["Uff."] }, { "drawWeapon": true }, { "wait": [2, 5] }, { "pose": "S_SIT" }
            ]
            """);
        Resident cook = new()
        {
            Key = "npc:jan", Name = "Jan", Instance = "PC_HERO", Profession = "BAU", Behaviors = [new CharacterBehavior { Block = "NPC_AI_DAY" }],
            Day = [new ResidentTask(300, 720, steps, "", 0, 0, 0, 0), new ResidentTask(720, 300, [], "", 0, 0, 900, 0)],
        };
        NpcSpec spec = ResidentFactory.Create(cook, content.Blocks);
        Node root = new TreeBuilder(registry, content.Trees).Build(CharacterTree.Compose(spec, content.Blocks), CharacterTree.Scope(spec, content.Blocks));
        Node[] nodes = [.. BehaviorTree.Walk(root)];
        string[] types = [.. nodes.Select(node => node.Type)];
        check("Day tree: every step is there", new[] { "UseMob", "Animate", "Say", "Gesture", "UseItem", "Wander", "DrawWeapon", "Wait", "MoveTo", "Face" }.All(types.Contains));
        check("Day tree: a branch for each entry", nodes.Count(node => node.Type == "Compare" && node.Describe() is "task == 0" or "task == 1") == 2);
        check("Day tree: goes back after a step elsewhere", nodes.Count(node => node.Type == "MoveTo" && node.Parent!.Parent!.Name != "is in place") == 4);
        check("Day tree: returns to work when led away", nodes.Any(node => node.Name == "is in place" && node.Children[0].Type == "InRange" && node.Children[1].Name == "goes to the place"));
        check("Day tree: named after the object", nodes.Any(node => node.Name == "05:00 Stove"));
        check("Day tree: an empty entry stands", cook.Day[1].Activity == DayThings.Standing);
        check("Day: gets what it needs", spec.Items.ContainsKey(new ItemInstance("ITFOMUTTONRAW")) && spec.Items.ContainsKey(new ItemInstance("ITMI_BROOM")));
        check("Day: weapon out on purpose", cook.Day[0].IsTraining && !cook.Day[0].IsSleep && new ResidentTask(0, 0, GameWork.Find("sleep")!, "", 0, 0, 0, 0).IsSleep);
        check("Day: a summoned copy takes its places along", cook.MovedTo(new Position(100, 0, 50)).Day[0] is { X: 100, Z: 50 } moved && moved.Do[1].At is { X: 600, Z: 50 });

        JsonNode sheet = ResidentSheet.Write(cook)["day"]![0]!["do"]!;
        check("Sheet: steps can be saved as they are", JsonSerializer.Serialize(sheet.Deserialize<List<DayStep>>(Json.Options)) == JsonSerializer.Serialize(steps) && sheet[0]!["mob"] is not null);
    }

    private static void Shipped(BehaviorContent content, Action<string, bool> check)
    {
        Resident[] residents = [.. content.Khorinis.Residents.Where(resident => !resident.IsBeast)];
        check("Day: everybody has something to do", residents.All(resident => resident.Day.All(task => task.Do.Count > 0)));
        DayStep[] all = [.. residents.SelectMany(resident => resident.Day).SelectMany(task => task.Do)];
        check("Day: known things only", all.All(step => step.Mob is null || DayThings.Objects.ContainsKey(step.Mob)) && all.All(step => step.Pose is null || DayThings.Poses.ContainsKey(step.Pose))
            && all.SelectMany(step => step.Animation ?? []).All(DayThings.Animations.ContainsKey));
        check("Objects: beds and full names", content.Stations.Stations.Any(station => station.Scheme == "BEDHIGH") && content.Stations.Stations.All(station => station.Model.StartsWith(station.Scheme + "_") || station.Model.StartsWith(station.Scheme + ".")));

        // The first object of an entry has to stand near it, or the character would only pretend.
        var lonely = residents.SelectMany(resident => resident.Day.Select(task => (resident.Key, Task: task, Mobs: task.Do.Where(step => step.Mob is not null && step.At is null).Select(step => step.Mob!).ToArray())))
            .Where(entry => entry.Mobs.Length > 0 && !entry.Task.IsSleep && !entry.Mobs.Any(mob => IsNear(content.Stations, mob, entry.Task.Position))).ToArray();
        check($"Day: objects stand where they are used: {string.Join(", ", lonely.Select(entry => $"{entry.Key} {entry.Mobs[0]}"))}", lonely.Length <= 2);
    }

    private static bool IsNear(StationMap map, string scheme, Position place) => map.Stations.Exists(station =>
        station.Scheme == scheme && new Position(station.X, station.Y, station.Z).DistanceTo(place).Centimeters <= NearObject);

    private static void Mistakes(Action<string, bool> check)
    {
        void Refuses(string name, string steps, string expected)
        {
            string problem = "";
            try
            {
                DayCheck.Demand("05:00-07:00", Read(steps), ["ITMI_RAKE"]);
            }
            catch (Exception error) when (error is InvalidDataException or JsonException)
            {
                problem = error.Message;
            }

            check($"Day: {name}: {problem}", expected.Length == 0 ? problem.Length == 0 : problem.Contains(expected));
        }

        Refuses("correct one passes", """[{ "mob": "STOVE" }, { "item": "ITMI_RAKE", "seconds": [5] }]""", "");
        Refuses("says which step", """[{ "mob": "STOVE" }, { "wait": [0] }]""", "routine 05:00-07:00, step 2");
        Refuses("unknown object", """[{ "mob": "STOWE" }]""", "STOVE");
        Refuses("unknown item", """[{ "item": "ITMI_NIC" }]""", "ITMI_NIC");
        Refuses("two things", """[{ "mob": "STOVE", "pose": "S_SIT" }]""", "exactly one");
        Refuses("nothing", """[{ "seconds": [5] }]""", "exactly one");
        Refuses("a movement as a pose", """[{ "pose": "T_PLUNDER" }]""", "S_");
        Refuses("time backwards", """[{ "mob": "STOVE", "seconds": [70, 40] }]""", "from and to");
        Refuses("unknown field", """[{ "mds": "STOVE" }]""", "mds");
    }

    private static void Upgrade(Action<string, bool> check)
    {
        static JsonNode Upgraded(string path, string body) => JsonNode.Parse(ContentUpgrade.Upgrade(new ContentEntry(new EntryKey(path, "", ""), EntryShape.File, 0, body)).Body)!;

        JsonNode person = Upgraded("npcs/a.json", """{"behaviors":[{"when":{"activity":"chair"},"do":[{"wait":1}]}],"day":[{"from":"05:00","to":"07:00","activity":"cookFarm","x":1},{"from":"07:00","to":"05:00","activity":"sleep","x":1}]}""");
        List<DayStep> cooking = person["day"]![0]!["do"].Deserialize<List<DayStep>>(Json.Options)!;
        check("Upgrade: an activity became steps", cooking[0].Mob == "STOVE" && cooking.Exists(step => step.At is not null) && person["day"]![0]!["activity"] is null && (int?)person["day"]![0]!["x"] == 1);
        check("Upgrade: sleep is a bed", (string?)person["day"]![1]!["do"]![0]!["mob"] == "BEDHIGH");
        check("Upgrade: a condition asks for the object", (string?)person["behaviors"]![0]!["when"]!["uses"] == "CHAIR");
        check("Upgrade: a dialogue too", Upgraded("dialogues.json", """{"when":{"activity":["eat","drink"]}}""")["when"]!["uses"]!.AsArray().Select(thing => (string?)thing).SequenceEqual(["ITFO_APPLE", "ITFO_BOOZE"]));
        check("Upgrade: every old name is known", new[] { "rakeField", "sweepFarm", "herbsFarm", "cookFarm", "farmEvening", "stand", "pee" }.All(name => OldActivities.Steps(name) is { Count: > 0 } steps && Passes(steps)));
    }

    private static bool Passes(List<DayStep> steps)
    {
        DayCheck.Demand("", steps);
        return true;
    }
}
