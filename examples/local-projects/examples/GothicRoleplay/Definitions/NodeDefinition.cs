using System.Text.Json;

namespace GothicRoleplay.Definitions;

/// <summary>
/// A tree node written in JSON:
/// <code>{ "type": "Sequence", "name": "fight", "abort": "Self", "children": [ ... ] }</code>
/// "type" picks a node from the registry, "name" is optional, children are in "children" (composites) or "child"
/// (decorators), and all other fields are parameters of the node. Fields that start with "//" are comments.
/// </summary>
public sealed class NodeDefinition
{
    public required string Type { get; init; }
    public string? Name { get; init; }
    public IReadOnlyDictionary<string, JsonElement> Args { get; init; } = new Dictionary<string, JsonElement>();
    public IReadOnlyList<NodeDefinition> Children { get; init; } = [];
    /// <summary>Place in the file, e.g. "trees/villager.json › life.eat › children[1]" (error messages).</summary>
    public string Path { get; init; } = "";
    /// <summary>
    /// Id of the node in the CEF editor ("@id"); fields that start with "@" are data of the editor and not parameters.
    /// </summary>
    public string? EditorId { get; init; }
    /// <summary>Position of the node on the canvas of the editor ("@x", "@y").</summary>
    public double? X { get; init; }
    public double? Y { get; init; }

    public static NodeDefinition Parse(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new TreeDefinitionException(path, Tr("a node must be a JSON object with the field 'type'."));
        string? type = null, name = null, editorId = null;
        double? x = null, y = null;
        var args = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        var children = new List<NodeDefinition>();
        foreach (JsonProperty property in element.EnumerateObject())
        {
            switch (property.Name)
            {
                case "type":
                    type = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
                    break;
                case "name":
                    name = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
                    break;
                case "children":
                    if (property.Value.ValueKind != JsonValueKind.Array) throw new TreeDefinitionException(path, Tr("'children' must be an array."));
                    int index = 0;
                    foreach (JsonElement child in property.Value.EnumerateArray())
                        children.Add(Parse(child, $"{path} › children[{index++}]"));
                    break;
                case "child":
                    children.Add(Parse(property.Value, $"{path} › child"));
                    break;
                case "@id":
                    editorId = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : property.Value.GetRawText();
                    break;
                case "@x":
                    x = property.Value.ValueKind == JsonValueKind.Number ? property.Value.GetDouble() : null;
                    break;
                case "@y":
                    y = property.Value.ValueKind == JsonValueKind.Number ? property.Value.GetDouble() : null;
                    break;
                default:
                    if (!property.Name.StartsWith("//", StringComparison.Ordinal) && !property.Name.StartsWith('@')) args[property.Name] = property.Value.Clone();
                    break;
            }
        }
        if (string.IsNullOrWhiteSpace(type)) throw new TreeDefinitionException(path, Tr("the field 'type' is missing."));
        return new NodeDefinition
        {
            Type = type, Name = name, Args = args, Children = children, EditorId = editorId, X = x, Y = y,
            Path = path + (editorId is null ? "" : $" [#{editorId}]") + (name is null ? $" ({type})" : $" \"{name}\""),
        };
    }

    /// <summary>A node made in code (the generator puts the root of an NPC together from modules).</summary>
    public static NodeDefinition Create(string type, string? name, object? args = null, params NodeDefinition[] children)
    {
        var values = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (args is not null)
        {
            JsonElement element = JsonSerializer.SerializeToElement(args);
            foreach (JsonProperty property in element.EnumerateObject()) values[property.Name] = property.Value.Clone();
        }
        return new NodeDefinition { Type = type, Name = name, Args = values, Children = children, Path = $"(generator) {type}" + (name is null ? "" : $" \"{name}\"") };
    }
}
