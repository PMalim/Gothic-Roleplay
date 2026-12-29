using System.Text.Json;
using System.Text.Json.Nodes;
using GothicOnline;
using GothicOnline.Api;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Nodes;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

/// <summary>Characters built of behaviour blocks and of their own behaviours, routines, and the change from archetypes.</summary>
static class BehaviorChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        Shipped(content, check);
        Own(content, registry, check);
        Mistakes(content, check);
        Parameters(content, check);
        Beasts(content, check);
        SkoloChecks(content, check);
        Upgrade(check);
    }

    private static IEnumerable<string> KeysNear(BehaviorContent content, float x, float z, float radius) =>
        content.Khorinis.Residents.Where(resident => resident.Day.Exists(task => MathF.Abs(task.X - x) < radius && MathF.Abs(task.Z - z) < radius)).Select(resident => resident.Key);

    private static void Shipped(BehaviorContent content, Action<string, bool> check)
    {
        check("Blocks: every kind has some", Enum.GetValues<BehaviorKind>().All(kind => content.Blocks.Blocks.Values.Any(block => block.Kind == kind)));
        check("Blocks: each says what it does", content.Blocks.Blocks.Values.All(block => block.Name!.Length > 0 && block.About.Length > 0));
        check("Routines: the whole day", content.Routines.Routines.Values.All(IsWholeDay));
        check("Profession: everybody from the game has one", content.Khorinis.Residents.Where(resident => !resident.IsBeast).All(resident => content.Blocks.Professions.ContainsKey(resident.Profession)));

        // The city gate and Lothar behind it, as in the game: two guards at the gate and nobody beside Lothar.
        check("City gate: exactly two guards", KeysNear(content, 7990, -6630, 400).Order().SequenceEqual(["mil_309_stadtwache", "mil_310_stadtwache"]));
        Resident lothar = content.Khorinis.Find("pal_203_lothar")!;
        check("City gate: Lothar stands alone", KeysNear(content, lothar.Day[0].X, lothar.Day[0].Z, 400).SequenceEqual([lothar.Key]));

        Resident[] workers = [.. new[] { "bau_952_vino", "bau_954_maleth", "bau_951_hilda" }.Select(key => content.Khorinis.Find(key)!)];
        check("Lobart's workers: own beds and lines", workers.Select(worker => worker.TaskAt(120).Position).Distinct().Count() == 3
            && workers.All(worker => worker.Behaviors.Exists(behavior => behavior.Block == "NPC_AI_TALK" && behavior.With!.ContainsKey("talkLines"))));
        check("Lobart's workers: work and eat together", workers.Select(worker => worker.TaskAt(9 * 60).Activity).SequenceEqual(["ITMI_RAKE", "ITMI_BROOM", "STOVE"])
            && workers.All(worker => worker.TaskAt(12 * 60 + 45).Activity is "CHAIR" or "THRONE"));
        check("Lobart's workers: have their tools", workers.All(worker => ResidentFactory.Create(worker, content.Blocks).Items.Count > 0));

        JsonObject sheet = ResidentSheet.Write(workers[0]);
        var again = sheet["behaviors"].Deserialize<List<CharacterBehavior>>(Json.Options)!;
        check("Sheet: behaviours can be saved as they are", JsonSerializer.Serialize(again) == JsonSerializer.Serialize(workers[0].Behaviors) && sheet["behaviors"]![0]!["block"] is not null);
    }

    private static bool IsWholeDay(Routine routine) =>
        Enumerable.Range(0, 1440 / 15).Select(quarter => quarter * 15).All(minute => routine.Day.Count(task =>
            Schedule.ParseMinutes(task.From) is var from && Schedule.ParseMinutes(task.To) is var to
            && (from <= to ? minute >= from && minute < to : minute >= from || minute < to)) == 1);

    private static void Own(BehaviorContent content, NodeRegistry registry, Action<string, bool> check)
    {
        CharacterBehavior[] own = Read("""
            [
              { "name": "wieczorem", "when": { "hours": ["20:00", "02:00"], "playerWithin": 5, "playerArmed": false, "attitude": "Friend", "chance": 50 },
                "do": [{ "lookAtPlayer": true }, { "say": ["Zimno dziś."] }, { "animation": "T_GREETNOV" }, { "wait": 2 }, { "useItem": "ITMI_BROOM" }], "every": 90 },
              { "name": "bije się", "when": { "enemy": true, "healthBelow": 80, "attacked": true }, "do": [{ "callHelp": true }, { "fight": true }, { "sheathe": true }], "every": 0 },
              { "name": "spacer", "when": { "uses": "S_LGUARD" }, "do": [{ "goTo": "PLACE_FARM_YARD" }, { "wander": 6 }, { "tree": "TREE_CALM_SHEATHE" }, { "flee": true }] },
              { "block": "NPC_AI_SHEATHE_WEAPON" }
            ]
            """);
        NpcSpec spec = SpecOf(content, own);
        Node root = new TreeBuilder(registry, content.Trees).Build(CharacterTree.Compose(spec, content.Blocks), CharacterTree.Scope(spec, content.Blocks));
        string[] types = [.. BehaviorTree.Walk(root).Select(node => node.Type)];
        check("Own behaviours: build in their order", root.Children.Select(child => child.Name).SequenceEqual(["wieczorem", "bije się", "spacer", "Chowa broń po walce"]));
        check("Own behaviours: every step is there", new[] { "Face", "Say", "Gesture", "Wait", "UseItem", "RaiseAlarm", "Sheathe", "MoveTo", "Wander", "Flee" }.All(types.Contains));
        check("Own behaviours: a fight has no pause", CharacterTree.Compose(spec, content.Blocks).Children[1] is { } fight
            && fight.Args["abort"].GetString() == "Self" && fight.Children.All(child => child.Type != "Cooldown"));
        check("Own behaviours: gets the item it uses", spec.Items.ContainsKey(new ItemInstance("ITMI_BROOM")));

        CharacterBehavior changed = Read("""[{ "block": "talk", "with": { "talkLines": ["Moje."] } }]""")[0];
        Dictionary<string, JsonElement> said = CharacterTree.Scope(SpecOf(content, changed), content.Blocks);
        ProfessionDef farmers = content.Blocks.Professions["BAU"];
        check("Block: own lines replace only themselves", said["talkLines"][0].GetString() == "Moje." && said["coldLines"].GetRawText() == farmers.With["coldLines"].GetRawText());
        check("Block: the shared one stays", farmers.With["talkLines"][0].GetString() != "Moje.");
        string[] asked = [.. BlockBook.Everyday.Select(block => content.Blocks.Find(block)!).SelectMany(block => CharacterTree.ParametersIn(content.Trees, block.Tree!))];
        check("Professions: each has every line the everyday blocks ask for", asked.Length > 0 && content.Blocks.Professions.Values.All(profession => profession.Name.Length > 0 && asked.All(profession.With.ContainsKey)));
        check("Professions: as the prefix of the instance", content.Khorinis.Residents.Where(resident => resident.Instance.Split('_')[0] is "PAL" or "MIL" or "KDW" or "SLD" or "NOV" && !resident.IsBeast)
            .All(resident => resident.Instance.StartsWith(resident.Profession + "_", StringComparison.Ordinal)));
        check("Residents: the everyday set when the file has no list", content.Khorinis.Find("mil_309_stadtwache")!.Behaviors.Select(behavior => behavior.Block).SequenceEqual(BlockBook.Everyday));
        check("Nobody has to do anything", CharacterTree.Compose(SpecOf(content), content.Blocks).Children.Count == 1);
    }

    private static void Mistakes(BehaviorContent content, Action<string, bool> check)
    {
        var rules = new BehaviorCheck(content.Blocks, content.Catalog, [.. content.Trees.Names], [.. content.Places.All.Select(place => place.Id)]);
        void Refuses(string name, string behavior, string expected)
        {
            string problem = "";
            try
            {
                rules.DemandList("Jan", Read($"[{behavior}]"));
            }
            catch (Exception error) when (error is InvalidDataException or JsonException)
            {
                problem = error.Message;
            }

            check($"Behaviours: {name}: {problem}", expected.Length == 0 ? problem.Length == 0 : problem.Contains(expected));
        }

        Refuses("correct one passes", """{ "block": "NPC_AI_CONVERSE" }""", "");
        Refuses("unknown block", """{ "block": "tanczy" }""", "tanczy");
        Refuses("block and own steps", """{ "block": "NPC_AI_CONVERSE", "do": [{ "wait": 1 }] }""", "own behaviour");
        Refuses("nothing to do", """{ "name": "x" }""", "at least one step");
        Refuses("tree and steps", """{ "tree": "TREE_CALM_SHEATHE", "do": [{ "wait": 1 }] }""", "only have one");
        Refuses("unknown tree", """{ "tree": "nie.ma" }""", "nie.ma");
        Refuses("two things in a step", """{ "do": [{ "wait": 1, "fight": true }] }""", "exactly one");
        Refuses("empty line", """{ "do": [{ "say": [""] }] }""", "no words");
        Refuses("bad hour", """{ "when": { "hours": ["rano", "12:00"] }, "do": [{ "wait": 1 }] }""", "rano");
        Refuses("unknown place", """{ "do": [{ "goTo": "nigdzie" }] }""", "nigdzie");
        Refuses("unknown item", """{ "do": [{ "useItem": "ITMI_NICZEGO" }] }""", "ITMI_NICZEGO");
        Refuses("chance over 100", """{ "when": { "chance": 150 }, "do": [{ "wait": 1 }] }""", "chance");
        Refuses("unknown field", """{ "kiedy": 1 }""", "kiedy");
    }

    private static void Parameters(BehaviorContent content, Action<string, bool> check)
    {
        check("Parameters: found in the tree", CharacterTree.ParametersIn(content.Trees, "TREE_WORLD_TALK").SequenceEqual(["coldLines", "friendLines", "refuseLines", "talkLines"]));
        check("Parameters: a nested tree does not ask for what it is given", !CharacterTree.ParametersIn(content.Trees, "TREE_WORLD_DEFEND").Contains("target"));
        check("Parameters: every block names real ones", content.Blocks.Blocks.Values.Where(block => block is { Tree: not null, With: not null })
            .All(block => block.With!.Keys.All(name => CharacterTree.ParametersIn(content.Trees, block.Tree!).Contains(name, StringComparer.OrdinalIgnoreCase))));
    }

    /// <summary>Everybody attacks wild beasts and monsters at sight, and they attack everybody. Sheep run away.</summary>
    private static void Enemies(BehaviorContent content, Action<string, bool> check)
    {
        var factions = content.Settings.Factions;
        check("Monsters: summoned creatures belong to them", new[] { "npc:skolo", "npc:werewolf", "npc:stonewolf" }.All(key => content.Khorinis.Find(key)!.Faction == "FAC_MONSTERS"));
        foreach (string wild in new[] { "FAC_MONSTERS", "FAC_PREDATORS" })
        {
            string[] calm = [.. factions.Where(faction => faction.Key != wild && faction.Key != "FAC_PREY" && faction.Value.GetValueOrDefault(wild) != Relation.Hostile).Select(faction => faction.Key)];
            check($"{wild}: every faction attacks at sight ({string.Join(", ", calm)})", calm.Length == 0);
            string[] spared = [.. factions.Keys.Where(other => other != wild && other != "FAC_PREY" && factions[wild].GetValueOrDefault(other) != Relation.Hostile)];
            check($"{wild}: attack everybody ({string.Join(", ", spared)})", spared.Length == 0 && factions[wild]["player"] == Relation.Hostile);
            check($"{wild}: friends among themselves, prey fears them", factions[wild][wild] == Relation.Friend && factions["FAC_PREY"][wild] == Relation.Fear);
        }

        check("Farmers: do not attack players", factions["FAC_LOBART"]["player"] == Relation.Neutral);
        check("Beasts: each is a wild beast, a monster or tame", content.Khorinis.Residents.Where(resident => resident.IsBeast)
            .All(resident => factions.ContainsKey(resident.Faction)));
    }

    private static void Beasts(BehaviorContent content, Action<string, bool> check)
    {
        Resident werewolf = content.Khorinis.Find("npc:werewolf")!;
        Resident wolf = content.Khorinis.Find("npc:wolf")!;
        check("Beasts: only when called", content.Khorinis.Residents.Where(resident => resident.IsBeast).All(resident => !resident.IsPlaced && resident.Look is null));
        check("Werewolf: body, claws and temper", werewolf is { Instance: "LAB_WEREWOLF", Faction: "FAC_MONSTERS", AttackRange: 210, Fight: WeaponMode.Fists }
            && werewolf.Behaviors.Select(behavior => behavior.Tree).SequenceEqual(["TREE_WEREWOLF_RETALIATE", "TREE_WEREWOLF_DEFEND", "TREE_WEREWOLF_GUARD"]));
        check("Werewolf: same detection and pursuit as WOLF", werewolf.SightRadius == wolf.SightRadius
            && new[] { "territory", "leash" }.All(name => ValueOf(werewolf, name) == ValueOf(wolf, name)));
        Enemies(content, check);

        Resident copy = wolf.MovedTo(new Position(100, 200, 300));
        check("Called copy: its day starts there", copy.Day[0].Position == new Position(100, 200, 300) && copy.Day.Count == wolf.Day.Count && wolf.Day[0].Position != copy.Day[0].Position);
        check("Other body: only when the body changes", !copy.HasOtherBody(wolf) && (copy with { Health = 1 }).HasOtherBody(wolf));

        static int ValueOf(Resident resident, string name) => resident.Behaviors.Select(behavior => behavior.With).First(with => with is not null && with.ContainsKey(name))![name].GetInt32();
    }

    private static void SkoloChecks(BehaviorContent content, Action<string, bool> check)
    {
        Resident skolo = content.Khorinis.Find("npc:skolo")!;
        check("Skolo: defence and retaliation use their own melee tree", skolo is { Instance: "LAB_SKOLO", AttackRange: 215 }
            && skolo.Behaviors.Select(b => b.Tree).SequenceEqual(["TREE_SKOLO_RETALIATE", "TREE_SKOLO_DEFEND", "TREE_WEREWOLF_GUARD"]));
        static IEnumerable<SkoloMove> Rolls(float range) => Enumerable.Range(0, 100).Select(i => SkoloCombat.Choose(range, i));
        static int Chances(float range, SkoloMove move) => Rolls(range).Count(m => m == move);
        check("Skolo: bite, double bite and slash in close quarters", Chances(125, SkoloMove.Bite) == 50
            && Chances(125, SkoloMove.Double) == 35 && Chances(125, SkoloMove.Slash) == 15);
        check("Skolo: four melee moves in the middle band", Rolls(160).ToHashSet().SetEquals(
            [SkoloMove.Bite, SkoloMove.Double, SkoloMove.Slash, SkoloMove.Maul]));
        check("Skolo: ranged edge of jaws", Chances(215, SkoloMove.Slash) == 55 && Chances(215, SkoloMove.Maul) == 45
            && Chances(223, SkoloMove.Maul) == 100 && Chances(224, SkoloMove.Approach) == 100);
        check("Skolo: charge or close the gap", Chances(269, SkoloMove.Pounce) == 0 && Chances(270, SkoloMove.Pounce) == 45
            && Chances(330, SkoloMove.Pounce) == 80 && Chances(395, SkoloMove.Approach) == 20
            && Chances(396, SkoloMove.Approach) == 100);
        check("Skolo: no scripted second damage on native attack tracks", SkoloCombat.Clip(SkoloMove.Slash) is null
            && SkoloCombat.Clip(SkoloMove.Pounce) is null);
        SkoloClip twice = SkoloCombat.Clip(SkoloMove.Double)!.Value;
        check("Skolo: double contacts at 360 and 760 ms only", twice.Next(0) == 9 && twice.Next(1) == 19
            && twice.Next(2) is null && twice.At(9).TotalMilliseconds == 360 && twice.At(19).TotalMilliseconds == 760);
        check("Skolo: evade a second bite by retreating or sidestepping", twice.InArc(200, 15)
            && !twice.InArc(214, 15) && !twice.InArc(160, 90));
        check("Skolo: bite and heavy strike contact frames", SkoloCombat.Clip(SkoloMove.Bite) is { First: 8, Second: null, End: 20 }
            && SkoloCombat.Clip(SkoloMove.Maul) is { First: 17, Second: null, End: 36 });
    }

    private static void Upgrade(Action<string, bool> check)
    {
        string Upgraded(string path, string body) => ContentUpgrade.Upgrade(new ContentEntry(new EntryKey(path, "", ""), EntryShape.File, 0, body)).Body;

        JsonNode person = JsonNode.Parse(Upgraded("npcs/jan.json", """{"name":"Jan","archetype":"resident-guard"}"""))!;
        check("Upgrade: archetype becomes profession and blocks", (string?)person["profession"] == "MIL" && person["archetype"] is null
            && (string?)person["behaviors"]![0]!["block"] == "NPC_AI_DEFEND" && person["behaviors"]!.AsArray().Count == BlockBook.Everyday.Count);
        JsonNode group = JsonNode.Parse(Upgraded("groups.json", """{"label":"X","archetype":"resident-citizen"}"""))!;
        check("Upgrade: groups have only a profession", (string?)group["profession"] == "VLK" && group["behaviors"] is null);
        JsonNode mapped = JsonNode.Parse(Upgraded("khorinis.json", """[{"Key":"a","Archetype":"resident-mage"}]"""))!;
        check("Upgrade: khorinis.json", (string?)mapped[0]!["Profession"] == "KDF" && (string?)mapped[0]!["Behaviors"]![0]!["Block"] == "NPC_AI_DEFEND");
        JsonNode dialogue = JsonNode.Parse(Upgraded("dialogues.json", """{"who":["raker","cook","resident-farmer","cook:hilda"],"text":"cook","if":{"said":"x","affinity":{"raker:vino":5}}}"""))!;
        check("Upgrade: dialogue people", dialogue["who"]!.AsArray().Select(who => (string?)who).SequenceEqual(["BAU", "bau_951_hilda"])
            && (string?)dialogue["text"] == "cook" && (int?)dialogue["if"]!["affinity"]!["bau_952_vino"] == 5);
        JsonNode own = JsonNode.Parse(Upgraded("npcs/ola.json", """{"name":"Ola","behaviors":[{"block":"answer-hunter","with":{"talkLines":["Moje."]}},{"block":"warn-farm","with":{"lines":["Precz."]}},{"tree":"social.greet","with":{"lines":["Hej."]}},{"block":"mob-timid"}]}"""))!;
        check("Upgrade: copies of blocks become the shared one and keep own lines", (string?)own["profession"] == "OUT" && (string?)own["behaviors"]![0]!["block"] == "NPC_AI_TALK"
            && (string?)own["behaviors"]![0]!["with"]!["talkLines"]![0] == "Moje." && (string?)own["behaviors"]![1]!["block"] == "NPC_AI_WARN" && (string?)own["behaviors"]![1]!["with"]!["warnLines"]![0] == "Precz."
            && (string?)own["behaviors"]![2]!["tree"] == "TREE_WORLD_GREET" && (string?)own["behaviors"]![2]!["with"]!["greetLines"]![0] == "Hej." && (string?)own["behaviors"]![3]!["block"] == "NPC_AI_MOB_TIMID");
        JsonNode guards = JsonNode.Parse(Upgraded("dialogues.json", """{"who":["guard","mage"]}"""))!;
        check("Upgrade: guards were also paladins, and mages those of water", guards["who"]!.AsArray().Select(who => (string?)who).SequenceEqual(["MIL", "PAL", "KDF", "KDW"]));
        JsonNode field = JsonNode.Parse(Upgraded("missions.json", """{"item":"ITPL_BEET","workers":["farmer","npc:mirka"]}"""))!;
        check("Upgrade: workers of a field", field["workers"]!.AsArray().Select(who => (string?)who).SequenceEqual(["BAU", "npc:bau_5001_mirka"]));
        JsonNode line = JsonNode.Parse(Upgraded("dialogues.json", """{"who":["lobart"],"text":"lobart","after":["lobart-gleba"],"when":{"any":[{"missionDone":"lobart-turnips"},{"dialogue":"npc:mirka/mirka-pomoc"}],"reputation":{"min":5,"khorinis":3},"fact":"zna-lobart"},"do":{"learn":["stew"],"guild":"militia"}}"""))!;
        check("Upgrade: working names become codes", JsonNode.DeepEquals(line, JsonNode.Parse("""{"who":["FAC_LOBART"],"text":"lobart","after":["DIA_LOBART_SOIL"],"when":{"any":[{"missionDone":"MIS_LOBART_TURNIPS"},{"dialogue":"npc:bau_5001_mirka/DIA_MIRKA_HELP"}],"reputation":{"min":5,"FAC_KHORINIS":3},"fact":"FACT_KNOWS_LOBART"},"do":{"learn":["RECIPE_STEW"],"guild":"GIL_MIL"}}""")));
        const string current = """{"who":["BAU"],  "text":"!"}""";
        check("Upgrade: a current entry stays as it is", Upgraded("dialogues.json", current) == current && Upgraded("npcs/a.json", """{"name":"A"}""") == """{"name":"A"}""");
    }

    private static CharacterBehavior[] Read(string json) => JsonSerializer.Deserialize<CharacterBehavior[]>(json, Json.Options)!;

    private static NpcSpec SpecOf(BehaviorContent content, params CharacterBehavior[] behaviors) => ResidentFactory.Create(
        new Resident { Key = "npc:jan", Name = "Jan", Instance = "PC_HERO", Profession = "BAU", Day = [new ResidentTask(0, 1440, [], "", 0, 0, 0, 0)], Behaviors = [.. behaviors] },
        content.Blocks);
}
