namespace GothicRoleplay.BehaviorTree;

/// <summary>The child runs once in the life of the agent; then the node repeats its result.</summary>
public sealed class Once(string? name, Node child) : Decorator(name, child)
{
    private NodeStatus? result;

    protected override NodeStatus Execute(BtContext context)
    {
        if (result is { } done) return done;
        NodeStatus status = Child.Tick(context);
        if (status != NodeStatus.Running) result = status;
        return status;
    }
}
