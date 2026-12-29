namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// A guard: runs its child only when the condition is met and checks it every tick; when it stops being met, it aborts the
/// child (Failure). Like a "Blackboard Condition" decorator with the Self abort.
/// </summary>
public sealed class Guard(string? name, Node child, Node condition) : Decorator(name, child)
{
    private readonly Node condition = condition;

    protected override NodeStatus Execute(BtContext context)
    {
        if (condition.Tick(context) != NodeStatus.Success)
        {
            Child.Abort(context);
            return NodeStatus.Failure;
        }
        return Child.Tick(context);
    }

    public override string Describe() => Tr("if ") + condition.Name + (condition.Describe() is { Length: > 0 } d ? " (" + d + ")" : "");
}
