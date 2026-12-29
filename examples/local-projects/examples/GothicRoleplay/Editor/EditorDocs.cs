using System.Text.Json;
using System.Text.Json.Nodes;

namespace GothicRoleplay.Editor;

/// <summary>
/// A tree in the form of the CEF editor and back. A node of the editor:
/// <code>{ "id": "n3", "type": "Wait", "name": "rest", "args": { "seconds": [2, 5] }, "children": [ ... ], "x": 120, "y": 40
/// }</code>
/// In a <c>behaviors/trees/*.json</c> file the same node is <c>{ "type": "Wait", "name": "rest", "seconds": [2, 5] }</c>
/// (the child of a decorator in "child", of a composite in "children").
/// </summary>
public static class EditorDocs
{
    public static readonly JsonSerializerOptions Relaxed = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions FileOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Ids of the nodes of a document: "@id" from the editor, or n0, n1… in depth-first order (the same for the same
    /// definition).
    /// </summary>
    public static Dictionary<NodeDefinition, string> AssignIds(NodeDefinition root)
    {
        var ids = new Dictionary<NodeDefinition, string>(ReferenceEqualityComparer.Instance);
        var used = new HashSet<string>(StringComparer.Ordinal);
        int next = 0;
        foreach (NodeDefinition definition in Walk(root))
        {
            string? id = definition.EditorId;
            if (id is null || !used.Add(id))
            {
                do id = "n" + next++; while (!used.Add(id));
            }
            ids[definition] = id;
        }
        return ids;
    }

    public static IEnumerable<NodeDefinition> Walk(NodeDefinition root)
    {
        yield return root;
        foreach (NodeDefinition child in root.Children)
            foreach (NodeDefinition inner in Walk(child)) yield return inner;
    }

    /// <summary>
    /// Definition → editor node. <paramref name="layout"/>: positions in depth-first order (from editor.layout) when the
    /// definition has none.
    /// </summary>
    public static JsonObject ToEditor(NodeDefinition root, IReadOnlyDictionary<NodeDefinition, string> ids, IReadOnlyList<double[]>? layout = null)
    {
        int index = 0;
        bool useLayout = layout is not null && layout.Count == Walk(root).Count();
        JsonObject Convert(NodeDefinition definition)
        {
            int position = index++;
            var args = new JsonObject();
            foreach ((string key, JsonElement value) in definition.Args) args[key] = JsonNode.Parse(value.GetRawText());
            var node = new JsonObject { ["id"] = ids[definition], ["type"] = definition.Type };
            if (definition.Name is { } name) node["name"] = name;
            node["args"] = args;
            node["children"] = new JsonArray([.. definition.Children.Select(child => (JsonNode)Convert(child))]);
            if (definition.X is { } x && definition.Y is { } y) { node["x"] = x; node["y"] = y; }
            else if (useLayout && layout![position] is [double lx, double ly]) { node["x"] = lx; node["y"] = ly; }
            return node;
        }
        return Convert(root);
    }

    /// <summary>
    /// Parameters of the character ($name → value), so the overview shows real values instead of parameter names.
    /// </summary>
    public static JsonObject ScopeOf(NpcSpec? spec, Characters.BlockBook blocks)
    {
        var scope = new JsonObject();
        if (spec is not null)
            foreach ((string name, JsonElement value) in Characters.CharacterTree.Scope(spec, blocks)) scope[name] = JsonNode.Parse(value.GetRawText());
        return scope;
    }

    /// <summary>
    /// Ids of the paths of built nodes: "n3" is a node of the document, "n3&gt;n1" is the node n1 of the tree inserted by n3
    /// (the page counts them the same way). So one subtree used in two places has two different states.
    /// </summary>
    public static IEnumerable<(Node Node, string Id)> Paths(Node root, Func<NodeDefinition, string?> idOf)
    {
        var stack = new Stack<(Node, string)>([(root, "")]);
        while (stack.TryPop(out var item))
        {
            (Node node, string prefix) = item;
            // Sources: own definition first, then the "Use" nodes that inserted it (the outermost last).
            for (int i = node.Sources.Count - 1; i >= 0; i--)
            {
                if (idOf(node.Sources[i]) is not { } id) continue;
                yield return (node, prefix + id);
                if (i > 0) prefix += id + ">";
            }
            foreach (Node child in node.Children) stack.Push((child, prefix));
        }
    }

    /// <summary>
    /// Editor node → definition (with id and position, so errors and the live view point at nodes on the canvas).
    /// </summary>
    public static NodeDefinition FromEditor(JsonElement node, string path = "editor", int depth = 0)
    {
        if (depth > 64) throw new TreeDefinitionException(path, Tr("the tree is too deep (over 64 levels)."));
        if (node.ValueKind != JsonValueKind.Object) throw new TreeDefinitionException(path, Tr("a node must be an object."));
        string type = node.TryGetProperty("type", out JsonElement t) && t.ValueKind == JsonValueKind.String ? t.GetString()! : "";
        if (type.Length == 0) throw new TreeDefinitionException(path, Tr("a node without a type."));
        string? id = node.TryGetProperty("id", out JsonElement i) && i.ValueKind == JsonValueKind.String ? i.GetString() : null;
        string? name = node.TryGetProperty("name", out JsonElement n) && n.ValueKind == JsonValueKind.String && n.GetString() is { Length: > 0 } s ? s : null;
        var args = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (node.TryGetProperty("args", out JsonElement a) && a.ValueKind == JsonValueKind.Object)
            foreach (JsonProperty property in a.EnumerateObject())
                if (!property.Name.StartsWith('@')) args[property.Name] = property.Value.Clone();
        string own = $"{path} [#{id}]" + (name is null ? $" ({type})" : $" \"{name}\"");
        var children = new List<NodeDefinition>();
        if (node.TryGetProperty("children", out JsonElement c) && c.ValueKind == JsonValueKind.Array)
            foreach (JsonElement child in c.EnumerateArray()) children.Add(FromEditor(child, own + " ›", depth + 1));
        double? x = node.TryGetProperty("x", out JsonElement xv) && xv.ValueKind == JsonValueKind.Number ? xv.GetDouble() : null;
        double? y = node.TryGetProperty("y", out JsonElement yv) && yv.ValueKind == JsonValueKind.Number ? yv.GetDouble() : null;
        return new NodeDefinition { Type = type, Name = name, Args = args, Children = children, EditorId = id, X = x, Y = y, Path = own };
    }

    /// <summary>
    /// Definition → JSON of a tree file (without editor data). A decorator gets "child", a composite "children".
    /// </summary>
    public static JsonObject ToFile(NodeDefinition definition, NodeRegistry registry)
    {
        var node = new JsonObject { ["type"] = definition.Type };
        if (definition.Name is { } name) node["name"] = name;
        foreach ((string key, JsonElement value) in definition.Args) node[key] = JsonNode.Parse(value.GetRawText());
        if (definition.Children.Count > 0)
        {
            bool single = registry.Find(definition.Type)?.Arity == NodeArity.One && definition.Children.Count == 1;
            if (single) node["child"] = ToFile(definition.Children[0], registry);
            else node["children"] = new JsonArray([.. definition.Children.Select(child => (JsonNode)ToFile(child, registry))]);
        }
        return node;
    }

    /// <summary>Positions of nodes in depth-first order (saves the layout of a tree from a file to editor.layout).</summary>
    public static double[][] Layout(NodeDefinition root) =>
        [.. Walk(root).Select(d => d.X is { } x && d.Y is { } y ? new[] { Math.Round(x), Math.Round(y) } : Array.Empty<double>())];

    /// <summary>
    /// JSON text of a tree to put into a file: like the rest of the file (indent of 2 spaces), starting from the level
    /// <paramref name="indent"/>.
    /// </summary>
    public static string FormatForFile(JsonNode tree, int indent)
    {
        string text = tree.ToJsonString(FileOptions).Replace("\r\n", "\n");
        string pad = new(' ', indent);
        return string.Join("\n", text.Split('\n').Select((line, index) => index == 0 ? line : pad + line));
    }
}
