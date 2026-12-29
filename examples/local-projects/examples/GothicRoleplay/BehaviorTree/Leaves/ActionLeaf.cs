namespace GothicRoleplay.BehaviorTree;

/// <summary>An activity from a function (may return Running).</summary>
public class ActionLeaf(string? name, Func<BtContext, NodeStatus> action, string description = "") : Node(name)
{
    protected override NodeStatus Execute(BtContext context) => action(context);
    public override string Describe() => description;
}
