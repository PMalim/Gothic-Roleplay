using System.Text.Json.Nodes;
using GothicRoleplay.Definitions;
using GothicRoleplay.Panel.Content;

/// <summary>Saving from a form changes only what the author changed and keeps the comments.</summary>
static class MergeChecks
{
    private const string Sample = """
        {
          // first
          "a": 1, // one
          "list": [ { "x": 1 }, { "x": 2 }, { "x": 3 } ],
          /* long */
          "nested": {
            "text": "ą \" // not a comment",
            "deep": [
              1, // kept
              2,
            ],
          },
          "last": true
        }
        """;

    public static void Run(string behaviors, Action<string, bool> check)
    {
        Case("a value", node => node["a"] = 5, ["// one", "/* long */", "// kept"]);
        Case("a new field", node => node["b"] = "x", ["// first", "// one"]);
        Case("a removed first field", node => Remove(node, "a"), ["/* long */"]);
        Case("a removed last field", node => Remove(node, "last"), ["// first", "/* long */"]);
        Case("a list item in the middle", node => node["list"]!.AsArray().RemoveAt(1), ["// first", "// kept"]);
        Case("a list item at the start", node => node["list"]!.AsArray().Insert(0, new JsonObject { ["x"] = 0 }), ["// kept"]);
        Case("everything in a list", node => node["list"] = new JsonArray(), ["// kept"]);
        Case("a deep item", node => node["nested"]!["deep"]!.AsArray().Add(3), ["// kept", "// one"]);
        Case("a type", node => node["nested"] = 4, ["// one"]);
        check("Merge: the same content keeps the text", JsonMerge.Apply(Sample, Parse(Sample)) == Sample.ReplaceLineEndings("\n"));
        RandomEdits(behaviors, check);

        void Case(string name, Action<JsonNode> edit, string[] comments)
        {
            JsonNode wanted = Parse(Sample);
            edit(wanted);
            string result = JsonMerge.Apply(Sample, wanted);
            check($"Merge: {name} has the right content", JsonNode.DeepEquals(Parse(result), wanted));
            check($"Merge: {name} keeps the comments", comments.All(result.Contains));
        }
    }

    /// <summary>Random edits of the shipped files: the result always reads back as wanted.</summary>
    private static void RandomEdits(string behaviors, Action<string, bool> check)
    {
        var random = new Random(7);
        foreach (string file in Directory.EnumerateFiles(Path.Combine(behaviors, "npcs"), "*.json").Append(Path.Combine(behaviors, "dialogues.json")))
        {
            string text = File.ReadAllText(file);
            int right = 0;
            int kept = 0;
            for (int i = 0; i < 150; i++)
            {
                JsonNode wanted = Parse(text);
                for (int edits = random.Next(1, 4); edits > 0; edits--)
                {
                    Mutate(wanted, random);
                }

                string result = JsonMerge.Apply(text, wanted);
                right += JsonNode.DeepEquals(Parse(result), wanted) ? 1 : 0;
                // The fallback writes the file anew, without the comment at the top.
                kept += result.Contains("//") ? 1 : 0;
            }

            check($"Merge: random edits of {Path.GetFileName(file)}", right == 150);
            check($"Merge: random edits of {Path.GetFileName(file)} keep comments", kept >= 145);
        }
    }

    private static void Mutate(JsonNode root, Random random)
    {
        List<JsonNode> containers = [.. Containers(root)];
        JsonNode target = containers[random.Next(containers.Count)];
        if (target is JsonArray items)
        {
            int at = random.Next(items.Count + 1);
            if (at < items.Count && random.Next(2) == 0) items.RemoveAt(at);
            else items.Insert(at, JsonValue.Create("nowy\n„tekst”"));
        }
        else if (target is JsonObject fields)
        {
            string[] names = [.. fields.Select(field => field.Key)];
            if (names.Length > 0 && random.Next(2) == 0) fields.Remove(names[random.Next(names.Length)]);
            else fields["nowe" + random.Next(100)] = random.Next(100);
        }
    }

    private static IEnumerable<JsonNode> Containers(JsonNode node)
    {
        yield return node;
        IEnumerable<JsonNode?> children = node is JsonArray items ? items : node.AsObject().Select(field => field.Value);
        foreach (JsonNode? child in children.ToArray())
        {
            if (child is JsonArray or JsonObject)
            {
                foreach (JsonNode inner in Containers(child)) yield return inner;
            }
        }
    }

    private static void Remove(JsonNode node, string name) => node.AsObject().Remove(name);

    private static JsonNode Parse(string text) => JsonNode.Parse(text, documentOptions: Json.DocumentOptions)!;
}
