namespace GothicRoleplay.BehaviorTree;

/// <summary>Always the same result after the child ends (an optional step or "surely not").</summary>
public sealed class ForceResult(string? name, Node child, NodeStatus result) : Decorator(name, child)
{
    protected override NodeStatus Execute(BtContext context) => Child.Tick(context) == NodeStatus.Running ? NodeStatus.Running : result;
    public override string Describe() => Tr("always ") + result;
}
