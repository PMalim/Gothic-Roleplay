namespace GothicRoleplay.Nodes;

/// <summary>A node that works on an <see cref="NpcAgent"/> (the owner of the tree context).</summary>
public abstract class NpcNode(string? name) : Node(name)
{
    protected static NpcAgent Agent(BtContext context) => context.OwnerAs<NpcAgent>();
}
