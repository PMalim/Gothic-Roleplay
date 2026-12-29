namespace GothicRoleplay.BehaviorTree;

/// <summary>A node with one child that changes its result or decides whether and how long to run it.</summary>
public abstract class Decorator : Node
{
    protected Decorator(string? name, Node child) : base(name)
    {
        Child = Adopt(child);
        Children = [Child];
    }

    public Node Child { get; }
    // Asked for with every tick of every node.
    public override IReadOnlyList<Node> Children { get; }
}
