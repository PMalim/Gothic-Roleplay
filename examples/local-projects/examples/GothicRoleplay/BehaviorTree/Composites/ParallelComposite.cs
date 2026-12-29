namespace GothicRoleplay.BehaviorTree;

public enum ParallelPolicy { One, All }

/// <summary>
/// All children in the same tick (e.g. "go to the campfire" and "look around"). Success by <c>success</c> (one / all),
/// failure by <c>failure</c>; once it is decided the others are aborted.
/// </summary>
public sealed class ParallelComposite(string? name, IEnumerable<Node> children, ParallelPolicy success = ParallelPolicy.All,
    ParallelPolicy failure = ParallelPolicy.One) : Composite(name, children)
{
    private NodeStatus?[] results = [];

    protected override void OnEnter(BtContext context) => results = new NodeStatus?[Children.Count];

    protected override NodeStatus Execute(BtContext context)
    {
        int succeeded = 0, failed = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            if (results[i] is null or NodeStatus.Running) results[i] = Children[i].Tick(context);
            if (results[i] == NodeStatus.Success) succeeded++;
            else if (results[i] == NodeStatus.Failure) failed++;
        }
        NodeStatus? outcome =
            failure == ParallelPolicy.One && failed > 0 ? NodeStatus.Failure :
            success == ParallelPolicy.One && succeeded > 0 ? NodeStatus.Success :
            failure == ParallelPolicy.All && failed == Children.Count ? NodeStatus.Failure :
            success == ParallelPolicy.All && succeeded == Children.Count ? NodeStatus.Success :
            succeeded + failed == Children.Count ? (succeeded > 0 ? NodeStatus.Success : NodeStatus.Failure) : null;
        if (outcome is null) return NodeStatus.Running;
        AbortOthers(context);
        return outcome.Value;
    }

    public override string Describe() => Tr($"success: {success}, failure: {failure}");
}
