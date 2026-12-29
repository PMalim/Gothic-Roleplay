namespace GothicRoleplay.BehaviorTree;

/// <summary>Children one by one until one does not fail (OR, priorities from the top).</summary>
public sealed class Selector(string? name, IEnumerable<Node> children, AbortType abort = AbortType.None) : Composite(name, children, abort)
{
    protected override NodeStatus Execute(BtContext context)
    {
        if (AbortsLower)
        {
            // LowerPriority: a higher-priority branch that starts now takes over from the running one.
            for (int i = 0; i < Current; i++)
            {
                NodeStatus status = Children[i].Tick(context);
                if (status == NodeStatus.Failure) continue;
                AbortOthers(context, i);
                Current = status == NodeStatus.Running ? i : 0;
                return status;
            }
        }
        while (Current < Children.Count)
        {
            NodeStatus status = Children[Current].Tick(context);
            if (status == NodeStatus.Running) return status;
            if (status == NodeStatus.Success) { Current = 0; return status; }
            Current++;
        }
        Current = 0;
        return NodeStatus.Failure;
    }
}
