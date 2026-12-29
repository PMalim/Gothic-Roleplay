using System.Text.Json;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Definitions;

/// <summary>
/// Named trees from the files <c>behaviors/trees/*.json</c>: <c>{ "trees": { "name": { node }, ... } }</c>. Subtrees are
/// inserted by the node <c>{ "type": "Use", "tree": "name", "with": { parameters } }</c>.
/// </summary>
public sealed class TreeLibrary
{
    public const string DirectoryName = "trees";

    private readonly Dictionary<string, NodeDefinition> trees = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> sources = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<string> Names => trees.Keys.Order();
    public NodeDefinition? Find(string name) => trees.GetValueOrDefault(name);
    public string? SourceOf(string name) => sources.GetValueOrDefault(name);

    public void Add(string name, NodeDefinition definition, string source)
    {
        if (sources.TryGetValue(name, out string? existing))
            throw new TreeDefinitionException(source, Tr($"the tree '{name}' is already defined in {existing}."));
        trees[name] = definition;
        sources[name] = source;
    }

    public void Read(string text, string displayName)
    {
        using JsonDocument document = JsonDocument.Parse(text, Json.DocumentOptions);
        if (!document.RootElement.TryGetProperty("trees", out JsonElement list) || list.ValueKind != JsonValueKind.Object)
            throw new TreeDefinitionException(displayName, Tr("the file must have an object 'trees': { 'name': { node } }."));
        foreach (JsonProperty tree in list.EnumerateObject())
            Add(tree.Name, NodeDefinition.Parse(tree.Value, $"{displayName} › {tree.Name}"), displayName);
    }

    public static TreeLibrary Load(ContentSet content)
    {
        var library = new TreeLibrary();
        foreach ((string name, string text) in content.In(DirectoryName))
        {
            string file = $"{DirectoryName}/{name}.json";
            try
            {
                library.Read(text, file);
            }
            catch (JsonException error)
            {
                throw new TreeDefinitionException(file, Tr("invalid JSON: ") + error.Message, error);
            }
        }

        return library;
    }
}
