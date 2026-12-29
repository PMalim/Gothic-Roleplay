namespace GothicRoleplay.Definitions;

public enum NodeArity { Leaf, One, Many }

/// <summary>A node type available in JSON: name, category, number of children, description and factory.</summary>
public sealed record NodeType(string Name, string Category, NodeArity Arity, string Description, string Parameters,
    Func<NodeArgs, IReadOnlyList<Node>, TreeBuilder, Node> Factory);
