using System.Text.Json;

namespace GothicRoleplay.Definitions;

/// <summary>
/// Builds live nodes from definitions: checks the type, the number of children and the parameters, and expands <c>Use</c>
/// subtrees.
/// </summary>
public sealed class TreeBuilder(NodeRegistry registry, TreeLibrary library, Action<string>? log = null)
{
    private static readonly IReadOnlyDictionary<string, JsonElement> NoScope = new Dictionary<string, JsonElement>();
    private readonly Stack<string> expanding = new();

    /// <summary>A pseudo node replaced by the routine of the character.</summary>
    public const string RoutineNode = "Routine";
    /// <summary>The parameter with the ready tree of the routine; missing when a tree is viewed without a character.</summary>
    public const string RoutineParameter = "routine";

    public NodeRegistry Registry { get; } = registry;
    public TreeLibrary Library { get; } = library;
    public Action<string> Log { get; } = log ?? (_ => { });

    public Node Build(NodeDefinition definition, IReadOnlyDictionary<string, JsonElement>? scope = null)
    {
        scope ??= NoScope;
        if (definition.Type.Equals("Use", StringComparison.OrdinalIgnoreCase)) return Expand(definition, scope);
        if (definition.Type.Equals(RoutineNode, StringComparison.OrdinalIgnoreCase)) return Routine(definition, scope);
        NodeType type = Registry.Find(definition.Type)
            ?? throw new TreeDefinitionException(definition.Path, Tr($"unknown node type '{definition.Type}'. {Suggest(definition.Type)}"));
        int count = definition.Children.Count;
        switch (type.Arity)
        {
            case NodeArity.Leaf when count > 0:
                throw new TreeDefinitionException(definition.Path, Tr($"{type.Name} is a leaf and cannot have children."));
            case NodeArity.One when count != 1:
                throw new TreeDefinitionException(definition.Path, Tr($"{type.Name} needs exactly one child in 'child'."));
            case NodeArity.Many when count == 0:
                throw new TreeDefinitionException(definition.Path, Tr($"{type.Name} needs children in 'children'."));
        }
        Node[] children = [.. definition.Children.Select(child => Build(child, scope))];
        var args = new NodeArgs(definition, scope);
        Node node;
        try { node = type.Factory(args, children, this); }
        catch (Exception error) when (error is not TreeDefinitionException)
        {
            throw new TreeDefinitionException(definition.Path, error.Message, error);
        }
        args.EnsureAllUsed();
        node.Type = type.Name;
        node.Sources.Add(definition);
        if (definition.Name is { } name) node.Name = name;
        else if (node.Name == node.GetType().Name) node.Name = type.Name;
        return node;
    }

    /// <summary>A node from a parameter (e.g. the condition of a guard: <c>"if": { "type": "Compare", ... }</c>).</summary>
    public Node BuildInline(NodeArgs args, string key)
    {
        JsonElement raw = args.Raw(key) ?? throw args.Error(Tr($"the node in '{key}' is missing."));
        return Build(NodeDefinition.Parse(raw, $"{args.Path} › {key}"), args.Scope);
    }

    private Node Routine(NodeDefinition definition, IReadOnlyDictionary<string, JsonElement> scope)
    {
        NodeDefinition tasks = scope.TryGetValue(RoutineParameter, out JsonElement routine)
            ? NodeDefinition.Parse(routine, Tr("routine"))
            : NodeDefinition.Create("Wait", Tr("routine of the character"), new { seconds = 5 });
        Node node = Build(tasks, scope);
        node.Sources.Add(definition);
        if (definition.Name is { } name) node.Name = name;
        return node;
    }

    private Node Expand(NodeDefinition definition, IReadOnlyDictionary<string, JsonElement> scope)
    {
        var args = new NodeArgs(definition, scope);
        string tree = args.Text("tree");
        var inner = new Dictionary<string, JsonElement>(scope, StringComparer.OrdinalIgnoreCase);
        if (args.Raw("with") is { } with)
        {
            if (with.ValueKind != JsonValueKind.Object) throw args.Error(Tr("'with' must be an object { 'parameter': value }."));
            foreach (JsonProperty property in with.EnumerateObject())
            {
                JsonElement value = property.Value;
                if (value.ValueKind == JsonValueKind.String && value.GetString() is ['$', .. string outer])
                    value = scope.TryGetValue(outer, out JsonElement bound) ? bound : throw args.MissingParameter(Tr($"'with.{property.Name}' refers to ${outer}, which was not given."));
                inner[property.Name] = value;
            }
        }
        args.EnsureAllUsed();
        NodeDefinition target = Library.Find(tree) ?? throw args.Error(Tr($"there is no tree '{tree}' in behaviors/trees (there are: {string.Join(", ", Library.Names.Take(40))})."));
        if (expanding.Contains(tree)) throw args.Error(Tr($"the tree '{tree}' uses itself ({string.Join(" › ", expanding.Reverse())} > {tree})."));
        expanding.Push(tree);
        try
        {
            Node node = Build(target, inner);
            node.Sources.Add(definition);
            if (definition.Name is { } name) node.Name = name;
            return node;
        }
        finally { expanding.Pop(); }
    }

    private string Suggest(string type)
    {
        string? close = Registry.All.Select(t => t.Name).OrderBy(name => Distance(name.ToLowerInvariant(), type.ToLowerInvariant())).FirstOrDefault();
        return close is null ? "" : Tr($"Did you mean '{close}'? (/bt nodes lists them all)");
    }

    internal static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }
}
