using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>The live view of the editor: built nodes know their place on the canvas.</summary>
internal static class EditorLiveChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, CheckThat Check, string contentDirectory)
    {
        CheckNodeIds(content, registry, Check);
        CheckPaths(content, registry, Check, contentDirectory);
    }

    private static void CheckNodeIds(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        // An editor document with ids builds, and every built node knows its editor node (live highlight).
        const string editorTree = """
            { "id": "r", "type": "Selector", "args": { "abort": "LowerPriority" }, "x": 10, "y": 20, "children": [
              { "id": "s", "type": "Sequence", "args": {}, "children": [
                { "id": "c", "type": "Compare", "args": { "key": "enemy", "op": "exists" }, "children": [] },
                { "id": "w", "type": "Wait", "args": { "seconds": [1, 2] }, "children": [] } ] },
              { "id": "u", "type": "Use", "args": { "tree": "TREE_CALM_SHEATHE" }, "children": [] } ] }
            """;
        using JsonDocument document = JsonDocument.Parse(editorTree);
        NodeDefinition root = EditorDocs.FromEditor(document.RootElement);
        Check("editor positions kept", root.X == 10 && root.Y == 20);
        var scope = CharacterTree.Scope(ResidentFactory.Create(content.Khorinis.Find("bau_950_lobart")!, content.Blocks), content.Blocks);
        Node editorBuilt = new TreeBuilder(registry, content.Trees).Build(root, scope);
        var ids = EditorDocs.AssignIds(root);
        var mapped = BehaviorTree.Walk(editorBuilt).SelectMany(node => node.Sources).Where(ids.ContainsKey).Select(d => ids[d]).ToHashSet();
        Check("editor ids reach built nodes", mapped.SetEquals(["r", "s", "c", "w", "u"]), string.Join(",", mapped));
        using JsonDocument bad = JsonDocument.Parse("""{ "id": "q7", "type": "Wait", "args": { "secnds": 2 }, "children": [] }""");
        try { new TreeBuilder(registry, content.Trees).Build(EditorDocs.FromEditor(bad.RootElement)); Check("editor error names the node", false); }
        catch (TreeDefinitionException error) { Check("editor error names the node", error.Message.Contains("[#q7]"), error.Message); }
    }

    private static void CheckPaths(BehaviorContent content, NodeRegistry registry, CheckThat Check, string contentDirectory)
    {
        // The routine comes from the character card, so its steps have no nodes on the canvas.
        static IEnumerable<Node> WalkOutsideRoutine(Node node) => node.Sources.Exists(source => source.Type == TreeBuilder.RoutineNode)
            ? [node]
            : node.Children.SelectMany(WalkOutsideRoutine).Prepend(node);
        JsonObject catalogJson = EditorCatalog.Build(registry, content);
        Check("editor catalog lists all node types and Use", catalogJson["types"]!.AsArray().Count == registry.All.Count() + 2);
        // Live states inside unfolded subtrees: every built node has its own path, also when one tree is used twice.
        Resident[] samples = [.. content.Khorinis.Residents.DistinctBy(resident => (resident.Profession, resident.IsCustom, resident.IsBeast ? resident.Key : "")), content.Khorinis.Find("bau_951_hilda")!];
        foreach (Resident resident in samples)
        {
            NpcSpec spec = ResidentFactory.Create(resident, content.Blocks);
            NodeDefinition composed = CharacterTree.Compose(spec, content.Blocks);
            var ids = EditorDocs.AssignIds(composed);
            foreach (string name in content.Trees.Names)
                foreach ((NodeDefinition definition, string id) in EditorDocs.AssignIds(content.Trees.Find(name)!)) ids[definition] = id;
            Node tree = new TreeBuilder(registry, content.Trees).Build(composed, CharacterTree.Scope(spec, content.Blocks));
            var paths = EditorDocs.Paths(tree, ids.GetValueOrDefault).ToList();
            Check($"editor paths unique: {resident.Key}", paths.Select(p => p.Id).Distinct().Count() == paths.Count);
            Check($"editor paths cover the tree: {resident.Key}", paths.Select(p => p.Node).Distinct().Count() == WalkOutsideRoutine(tree).Count());
        }
        Check("editor catalog lists trees", catalogJson["trees"]!.AsArray().Count == content.Trees.Names.Count());
        WritePreview(content, catalogJson, samples, contentDirectory);
    }

    /// <summary>Data for the page outside the game (examples/GothicRoleplay/Editor/web/BT-EDITOR.HTML opened in a browser).</summary>
    private static void WritePreview(BehaviorContent content, JsonObject catalogJson, Resident[] samples, string contentDirectory)
    {
        var trees = new JsonObject();
        foreach (string name in content.Trees.Names)
        {
            NodeDefinition definition = content.Trees.Find(name)!;
            trees[name] = new JsonObject { ["file"] = content.Trees.SourceOf(name), ["root"] = EditorDocs.ToEditor(definition, EditorDocs.AssignIds(definition)) };
        }
        var npcRoots = new JsonObject();
        var npcs = new JsonArray();
        int index = 0;
        foreach (Resident resident in samples)
        {
            NpcSpec spec = ResidentFactory.Create(resident, content.Blocks);
            NodeDefinition composed = CharacterTree.Compose(spec, content.Blocks);
            npcRoots[resident.Key] = EditorDocs.ToEditor(composed, EditorDocs.AssignIds(composed));
            int[] rgb = content.Settings.Colors.GetValueOrDefault(resident.Faction) ?? [210, 210, 210];
            var needs = new JsonObject();
            foreach (string need in resident.Needs.Keys) needs[need] = 0.3;
            npcs.Add(new JsonObject
            {
                ["i"] = index, ["id"] = 100 + index, ["x"] = index * 300, ["y"] = 0, ["z"] = 0, ["activity"] = "work", ["name"] = spec.Name, ["label"] = resident.Label, ["faction"] = resident.Faction, ["alive"] = true, ["hosted"] = false,
                ["d"] = 4 + index * 7.5, ["mode"] = null, ["color"] = $"#{rgb[0]:X2}{rgb[1]:X2}{rgb[2]:X2}", ["key"] = resident.Key, ["path"] = "",
                ["needs"] = needs, ["scope"] = EditorDocs.ScopeOf(spec, content.Blocks),
                ["modules"] = new JsonArray([.. resident.Behaviors.Select(behavior => (JsonNode)CharacterTree.NameOf(behavior, content.Blocks))]),
                ["params"] = new JsonArray([.. CharacterTree.Scope(spec, content.Blocks).Keys.Order().Select(k => (JsonNode)("$" + k))]),
            });
            index++;
        }
        var mock = new JsonObject { ["catalog"] = catalogJson, ["trees"] = trees, ["npcRoots"] = npcRoots, ["npcs"] = npcs };
        string web = Path.GetFullPath(Path.Combine(contentDirectory, "../Editor/web/dev"));
        Directory.CreateDirectory(web);
        File.WriteAllText(Path.Combine(web, "mock-data.js"), "// Generated by tests/GothicRoleplay.Checks: data for a preview of the editor outside the game.\nwindow.BTE_MOCK = " + mock.ToJsonString(EditorDocs.Relaxed) + ";\n");
        Console.WriteLine($"Editor: catalog {catalogJson.ToJsonString().Length / 1024} KB; preview data in {web}");
    }
}
