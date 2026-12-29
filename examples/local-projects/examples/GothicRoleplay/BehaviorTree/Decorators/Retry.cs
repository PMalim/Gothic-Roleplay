namespace GothicRoleplay.BehaviorTree;

/// <summary>Tries the child again after a failure, at most <c>attempts</c> times (one try per tick).</summary>
public sealed class Retry(string? name, Node child, int attempts) : Decorator(name, child)
{
    private int tries;

    protected override void OnEnter(BtContext context) => tries = 0;

    protected override NodeStatus Execute(BtContext context)
    {
        NodeStatus status = Child.Tick(context);
        if (status != NodeStatus.Failure) return status;
        return ++tries >= attempts ? NodeStatus.Failure : NodeStatus.Running;
    }

    public override string Describe() => Tr($"try {tries + 1}/{attempts}");
}
