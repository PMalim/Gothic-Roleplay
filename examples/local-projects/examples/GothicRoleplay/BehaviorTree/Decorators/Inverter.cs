namespace GothicRoleplay.BehaviorTree;

/// <summary>Turns Success ↔ Failure (Running stays).</summary>
public sealed class Inverter(string? name, Node child) : Decorator(name, child)
{
    public override bool IsConditional => Child.IsConditional;
    protected override NodeStatus Execute(BtContext context) => Child.Tick(context) switch
    {
        NodeStatus.Success => NodeStatus.Failure,
        NodeStatus.Failure => NodeStatus.Success,
        _ => NodeStatus.Running,
    };
}
