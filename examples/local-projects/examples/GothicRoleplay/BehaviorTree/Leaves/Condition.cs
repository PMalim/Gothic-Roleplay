namespace GothicRoleplay.BehaviorTree;

/// <summary>A condition from a function (Success / Failure, without side effects).</summary>
public class Condition(string? name, Func<BtContext, bool> test, string description = "") : Node(name)
{
    public override bool IsConditional => true;
    protected override NodeStatus Execute(BtContext context) => test(context) ? NodeStatus.Success : NodeStatus.Failure;
    public override string Describe() => description;
}
