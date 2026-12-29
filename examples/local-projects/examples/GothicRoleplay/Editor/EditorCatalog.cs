using System.Text.Json;
using System.Text.Json.Nodes;

namespace GothicRoleplay.Editor;

/// <summary>
/// Everything the CEF editor needs for its palette and hints: node types with fields, named trees, characters and lists of
/// values (targets, blackboard keys, animations, needs, places, score sources). Made from the registry and the content of
/// behaviors/, so a new node in C# or a new tree in JSON shows in the editor at once.
/// </summary>
public static class EditorCatalog
{
    private static readonly string[] SenseKeys =
        ["enemy", "danger", "threat", "prey", "friend", "player", "herder", "attacker", "player.armed", "player.attitude", "player.guild", "talk", "health", "hosted", "armed", "activity", "asleep", "trains", "task", "kill", "spot"];
    private static readonly string[] GlobalKeys = ["global.alarm", "global.night", "global.hour", "global.minute", "global.time"];
    private static readonly string[] BaseTargets = ["enemy", "danger", "threat", "prey", "friend", "player", "herder", "attacker", "here", "home", "global:alarm", "bb:kill", "bb:spot"];
    private static readonly string[] BaseAnims =
    [
        "T_STAND_2_SIT", "S_SIT", "T_SIT_2_STAND", "T_STAND_2_SLEEPGROUND", "S_SLEEPGROUND", "T_SLEEPGROUND_2_STAND",
        "T_STAND_2_PRAY", "S_PRAY", "T_PRAY_2_STAND", "T_STAND_2_HGUARD", "S_HGUARD", "T_HGUARD_2_STAND",
        "T_STAND_2_LGUARD", "S_LGUARD", "T_LGUARD_2_STAND", "T_STAND_2_WASH", "S_WASH", "T_WASH_2_STAND",
        "T_GREETNOV", "T_COMEOVERHERE", "T_YES", "T_NO", "T_DONTKNOW", "T_WATCHFIGHT_OHNO", "T_LOOK", "T_EAT",
        "T_WARN", "R_HOWL", "R_GROWL", "R_SCRATCH", "R_ROAM1", "R_ROAM2", "R_ROAM3",
    ];
    private static readonly string[] Curves = ["linear", "quadratic", "inverse", "logistic", "step"];

    public static JsonObject Build(NodeRegistry registry, BehaviorContent content)
    {
        var types = new JsonArray();
        types.Add(Type("Use", Tr("0. Subtrees"), "leaf", EditorSchema.UseDescription, EditorSchema.Params["Use"]));
        types.Add(Type(TreeBuilder.RoutineNode, Tr("0. Subtrees"), "leaf", EditorSchema.RoutineDescription, []));
        foreach (NodeType type in registry.All)
        {
            string arity = type.Arity switch { NodeArity.Leaf => "leaf", NodeArity.One => "one", _ => "many" };
            types.Add(Type(type.Name, type.Category, arity, type.Description, EditorSchema.Params.GetValueOrDefault(type.Name) ?? []));
        }

        // What the content already uses: keys, animations, $parameters (suggestions in the fields).
        var keys = new SortedSet<string>(SenseKeys.Concat(GlobalKeys), StringComparer.OrdinalIgnoreCase);
        var anims = new SortedSet<string>(BaseAnims, StringComparer.OrdinalIgnoreCase);
        var targets = new SortedSet<string>(BaseTargets, StringComparer.OrdinalIgnoreCase);
        var parameters = new SortedSet<string>(StringComparer.OrdinalIgnoreCase) { "$name", "$label", "$faction", "$reach" };
        var trees = new JsonArray();
        foreach (string name in content.Trees.Names)
        {
            NodeDefinition root = content.Trees.Find(name)!;
            var used = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (NodeDefinition definition in EditorDocs.Walk(root))
            {
                foreach ((string key, JsonElement value) in definition.Args)
                {
                    foreach (string text in Strings(value))
                    {
                        if (text.StartsWith('$')) { used.Add(text); parameters.Add(text); continue; }
                        switch (key.ToLowerInvariant())
                        {
                            case "enter" or "loop" or "exit" or "anim": anims.Add(text); break;
                            case "key" when definition.Type is "Compare" or "SetValue" or "UsePlace": keys.Add(text); break;
                            case "target" or "from" or "around" or "about": targets.Add(text); break;
                        }
                    }
                }
            }
            trees.Add(new JsonObject
            {
                ["name"] = name,
                ["file"] = content.Trees.SourceOf(name),
                ["root"] = root.Type,
                ["nodes"] = EditorDocs.Walk(root).Count(),
                ["params"] = new JsonArray([.. used.Select(p => (JsonNode)p)]),
                // The whole tree: the overview (BT-FLOW.JS) unfolds subtrees in place with it.
                ["tree"] = EditorDocs.ToEditor(root, EditorDocs.AssignIds(root)),
            });
        }

        var needs = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var characters = new JsonArray();
        foreach (WorldData.Resident resident in content.Khorinis.Residents.OrderByDescending(resident => resident.IsCustom).ThenBy(resident => resident.Name, StringComparer.CurrentCulture))
        {
            needs.UnionWith(resident.Needs.Keys);
            characters.Add(new JsonObject { ["id"] = resident.Key, ["label"] = $"{resident.Name}, {resident.Label}" });
        }

        foreach (string p in content.Blocks.Blocks.Values.SelectMany(block => block.With?.Keys ?? Enumerable.Empty<string>())) parameters.Add("$" + p);
        foreach (string need in needs) keys.Add("need." + need);
        foreach (Place place in content.Places.All) targets.Add("at:" + place.Id);

        var scores = new List<string> { "health", "night", "day", "random", "const:0.5" };
        scores.AddRange(needs.Select(n => "need:" + n));
        scores.AddRange(Characters.Day.DayThings.Objects.Keys.Select(a => "activity:" + a));
        scores.AddRange(["has:enemy", "has:danger", "has:prey", "has:player", "has:kill", "has:asleep", "bb:health"]);

        return new JsonObject
        {
            ["types"] = types,
            ["trees"] = trees,
            ["characters"] = characters,
            ["mobs"] = Mobs.MobCatalog.Build(content),
            ["suggest"] = new JsonObject
            {
                ["target"] = List(targets),
                ["key"] = List(keys),
                ["anim"] = List(anims),
                ["need"] = List(needs),
                ["placeKind"] = List(content.Places.Kinds),
                ["placeId"] = List(content.Places.All.Select(p => p.Id)),
                ["score"] = List(scores),
                ["curve"] = List(Curves),
                ["param"] = List(parameters),
                ["tree"] = List(content.Trees.Names),
            },
        };
    }

    private static JsonObject Type(string name, string category, string arity, string description, IEnumerable<ParamSpec> parameters) => new()
    {
        ["name"] = name,
        ["category"] = category,
        ["arity"] = arity,
        ["description"] = description,
        ["params"] = new JsonArray([.. parameters.Select(p => (JsonNode)new JsonObject
        {
            ["name"] = p.Name,
            ["kind"] = JsonNamingPolicy.CamelCase.ConvertName(p.Kind.ToString()),
            ["default"] = p.Default,
            ["hint"] = p.Hint,
            ["required"] = p.Required,
            ["options"] = p.Options is null ? null : new JsonArray([.. p.Options.Select(o => (JsonNode)o)]),
        })]),
    };

    private static JsonArray List(IEnumerable<string> values) => new([.. values.Select(v => (JsonNode)v)]);

    private static IEnumerable<string> Strings(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String) yield return value.GetString()!;
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in value.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String) yield return item.GetString()!;
    }
}
