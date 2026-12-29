namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// Children one by one; the first Failure ends the whole with failure (AND). With <c>resumeWithin</c> an interrupted
/// sequence returns to the step it stopped at, if no more time has passed and the conditions before it are still met.
/// </summary>
public sealed class Sequence(string? name, IEnumerable<Node> children, AbortType abort = AbortType.None, TimeSpan? resumeWithin = null) : Composite(name, children, abort)
{
    private int interrupted;
    private TimeSpan interruptedAt;

    protected override void OnEnter(BtContext context)
    {
        bool canResume = interrupted > 0 && resumeWithin is { } limit && context.Now - interruptedAt <= limit && StillHolds(context, interrupted);
        Current = canResume ? interrupted : 0;
        interrupted = 0;
    }

    protected override void OnAbort(BtContext context)
    {
        interrupted = Current;
        interruptedAt = context.Now;
        Current = 0;
    }

    private bool StillHolds(BtContext context, int before)
    {
        for (int i = 0; i < before; i++)
        {
            if (Children[i].IsConditional && Children[i].Tick(context) == NodeStatus.Failure) return false;
        }

        return true;
    }

    protected override NodeStatus Execute(BtContext context)
    {
        if (AbortsSelf)
        {
            // Self: the conditions this sequence already passed must still hold.
            if (!StillHolds(context, Current))
            {
                AbortOthers(context);
                Current = 0;
                return NodeStatus.Failure;
            }
        }
        while (Current < Children.Count)
        {
            NodeStatus status = Children[Current].Tick(context);
            if (status == NodeStatus.Running) return status;
            if (status == NodeStatus.Failure) { Current = 0; return status; }
            Current++;
        }
        Current = 0;
        return NodeStatus.Success;
    }
}
