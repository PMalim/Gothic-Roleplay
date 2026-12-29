namespace GothicRoleplay.BehaviorTree;

/// <summary>A Selector or Sequence in random order (shuffled on every entry), for a less predictable behaviour.</summary>
public sealed class RandomComposite(string? name, IEnumerable<Node> children, bool sequence) : Composite(name, children)
{
    private int[] order = [];

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        order = [.. Enumerable.Range(0, Children.Count)];
        context.Random.Shuffle(order);
    }

    protected override NodeStatus Execute(BtContext context)
    {
        while (Current < order.Length)
        {
            NodeStatus status = Children[order[Current]].Tick(context);
            if (status == NodeStatus.Running) return status;
            if (status == (sequence ? NodeStatus.Failure : NodeStatus.Success)) { Current = 0; return status; }
            Current++;
        }
        Current = 0;
        return sequence ? NodeStatus.Success : NodeStatus.Failure;
    }

    public override string Describe() => sequence ? Tr("random order, all") : Tr("random order, first success");
}
