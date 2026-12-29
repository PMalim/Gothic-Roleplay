namespace GothicRoleplay.Nodes;

/// <summary>A condition: the NPC has a host (a player nearby really simulates it).</summary>
public sealed class Hosted() : NpcNode(null)
{
    public override bool IsConditional => true;
    protected override NodeStatus Execute(BtContext context) => Agent(context).Hosted ? NodeStatus.Success : NodeStatus.Failure;
}
