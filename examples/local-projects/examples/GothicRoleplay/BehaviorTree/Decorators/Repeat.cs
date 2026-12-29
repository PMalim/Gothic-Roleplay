namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// Repeats its child <c>count</c> times (−1: endlessly). With <c>untilFailure</c> it succeeds at the first failure of the
/// child (a loop "as long as it works"); without it a failure of the child ends the loop with failure. One round per tick: a
/// loop never hangs the server.
/// </summary>
public sealed class Repeat(string? name, Node child, int count, bool untilFailure) : Decorator(name, child)
{
    private int done;

    protected override void OnEnter(BtContext context) => done = 0;

    protected override NodeStatus Execute(BtContext context)
    {
        NodeStatus status = Child.Tick(context);
        if (status == NodeStatus.Running) return status;
        if (status == NodeStatus.Failure) return untilFailure ? NodeStatus.Success : NodeStatus.Failure;
        done++;
        return count >= 0 && done >= count ? NodeStatus.Success : NodeStatus.Running;
    }

    public override string Describe() => (count < 0 ? Tr("endless") : $"{done}/{count}") + (untilFailure ? Tr(", until failure") : "");
}
