using System.Globalization;
using System.Text;

namespace GothicRoleplay.Definitions;

/// <summary>
/// The palette of nodes. The engine registers the general ones (<see cref="BuiltinNodes"/>), the gamemode those of NPCs
/// (movement, fight, animations, senses). <c>/bt nodes</c> prints it.
/// </summary>
public sealed class NodeRegistry
{
    private readonly Dictionary<string, NodeType> types = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Func<string, Func<BtContext, double>?>> scoreSources = [];

    public IEnumerable<NodeType> All => types.Values.OrderBy(type => type.Category).ThenBy(type => type.Name);

    public void Add(string name, string category, NodeArity arity, string description, string parameters,
        Func<NodeArgs, IReadOnlyList<Node>, TreeBuilder, Node> factory)
    {
        if (!types.TryAdd(name, new NodeType(name, category, arity, description, parameters, factory)))
            throw new InvalidOperationException(Tr($"Node '{name}' is already registered."));
    }

    public NodeType? Find(string name) => types.GetValueOrDefault(name);

    /// <summary>
    /// A source of a value 0..1 for utility scores. Built in: a number, "const:0.4", "bb:key", "global:key", "random". The
    /// gamemode adds its own prefixes (e.g. "need:hunger", "trait:courage"); the resolver returns null for an unknown
    /// source.
    /// </summary>
    public void AddScoreSource(Func<string, Func<BtContext, double>?> resolver) => scoreSources.Add(resolver);

    public Func<BtContext, double> ResolveScore(string source, NodeArgs args)
    {
        if (double.TryParse(source, NumberStyles.Float, CultureInfo.InvariantCulture, out double constant)) return _ => constant;
        if (source.StartsWith("const:", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(source[6..], NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return _ => value;
        if (source.Equals("random", StringComparison.OrdinalIgnoreCase)) return context => context.Random.NextDouble();
        if (source.StartsWith("bb:", StringComparison.OrdinalIgnoreCase)) { string key = source[3..]; return context => Blackboard.ToNumber(context.Board.Get(key)) ?? 0; }
        if (source.StartsWith("global:", StringComparison.OrdinalIgnoreCase)) { string key = source[7..]; return context => Blackboard.ToNumber(context.Global.Get(key)) ?? 0; }
        foreach (var resolver in scoreSources)
            if (resolver(source) is { } input) return input;
        throw args.Error(Tr($"unknown score source '{source}' (e.g. 0.5, const:0.5, random, bb:key, global:key, need:hunger, trait:courage, activity:STOVE, health, night)."));
    }

    /// <summary>
    /// The palette in Markdown (documentation made from the code: <c>/bt nodes</c> writes it to behaviors/NODES.md).
    /// </summary>
    public string Describe()
    {
        var text = new StringBuilder(Tr("# Behaviour tree nodes\n\nGenerated from the registry (`/bt nodes`). Common fields: `type`, `name`, `children` (composite) or `child` (decorator).\n"));
        foreach (var category in All.GroupBy(type => type.Category))
        {
            text.Append("\n## ").Append(category.Key).Append(Tr("\n\n| Node | Children | Description | Parameters |\n|---|---|---|---|\n"));
            foreach (NodeType type in category)
            {
                string arity = type.Arity switch { NodeArity.Leaf => "—", NodeArity.One => "1 (`child`)", _ => "wielu (`children`)" };
                text.Append($"| `{type.Name}` | {arity} | {type.Description} | {type.Parameters.Replace("|", "\\|")} |\n");
            }
        }
        return text.ToString();
    }
}
