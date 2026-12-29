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

/// <summary>The tree editor: its schema, documents and tree files.</summary>
internal static class EditorDocumentChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        CheckSchema(registry, Check);
        CheckRoundTrips(content, registry, Check);
        CheckTreeFiles(Check);
    }

    private static void CheckSchema(NodeRegistry registry, CheckThat Check)
    {
        foreach (NodeType type in registry.All)
        {
            bool known = EditorSchema.Params.TryGetValue(type.Name, out ParamSpec[]? fields);
            Check($"editor schema has {type.Name}", known);
            if (!known) continue;
            // Every `name` in the registry's parameter text is a field of the schema and the other way round.
            var described = System.Text.RegularExpressions.Regex.Matches(type.Parameters, "`([A-Za-z]+)`").Select(m => m.Groups[1].Value)
                .Where(name => name is not ("source" or "curve" or "slope" or "exponent" or "offset" or "threshold")).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (ParamSpec field in fields!) Check($"editor field {type.Name}.{field.Name} is described in the registry", described.Contains(field.Name), type.Parameters);
            foreach (string name in described) Check($"registry parameter {type.Name}.{name} has an editor field", fields.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
        }
    }

    private static void CheckRoundTrips(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        foreach (string name in content.Trees.Names)
        {
            NodeDefinition original = content.Trees.Find(name)!;
            var ids = EditorDocs.AssignIds(original);
            JsonObject editorJson = EditorDocs.ToEditor(original, ids);
            using JsonDocument editorDocument = JsonDocument.Parse(editorJson.ToJsonString());
            NodeDefinition back = EditorDocs.FromEditor(editorDocument.RootElement);
            string expected = EditorDocs.ToFile(original, registry).ToJsonString();
            Check($"editor round trip {name}", EditorDocs.ToFile(back, registry).ToJsonString() == expected);
            using JsonDocument fileDocument = JsonDocument.Parse(EditorDocs.ToFile(back, registry).ToJsonString());
            Check($"editor file form parses back {name}", EditorDocs.ToFile(NodeDefinition.Parse(fileDocument.RootElement, name), registry).ToJsonString() == expected);
            Check($"editor ids unique {name}", ids.Values.Distinct().Count() == ids.Count);
        }
    }

    private static void CheckTreeFiles(CheckThat Check)
    {
        const string sample = "{\n  // komentarz zostaje\n  \"trees\": {\n    \"a\": { \"type\": \"Wait\", \"seconds\": 1 }, // też ten\n    \"b\": { \"type\": \"Fail\" },\n  }\n}\n";
        var replacement = new JsonObject { ["type"] = "Wait", ["name"] = "zmienione ąę", ["seconds"] = new JsonArray(2, 5) };
        string replaced = TreeFiles.Upsert(sample, "a", replacement);
        Check("tree file: comments kept", replaced.Contains("// komentarz zostaje") && replaced.Contains("// też ten"), replaced);
        Check("tree file: replaced", replaced.Contains("zmienione ąę") && !replaced.Contains("\"seconds\": 1 }"), replaced);
        string appended = TreeFiles.Upsert(replaced, "c.new", new JsonObject { ["type"] = "Succeed" });
        var library = new TreeLibrary();
        string temp = Path.Combine(Path.GetTempPath(), "npcb-tree-file-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(temp, appended);
        try { library.Read(File.ReadAllText(temp), "test.json"); } finally { File.Delete(temp); }
        Check("tree file: append keeps all trees", library.Names.SequenceEqual(["a", "b", "c.new"]), appended);
        Check("tree file: new file template", TreeFiles.Upsert(TreeFiles.NewFileText, "x", new JsonObject { ["type"] = "Fail" }).Contains("\"x\": {"));
    }
}
