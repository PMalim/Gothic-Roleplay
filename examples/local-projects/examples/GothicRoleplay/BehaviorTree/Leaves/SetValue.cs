namespace GothicRoleplay.BehaviorTree;

/// <summary>Writes a value to the blackboard (null removes the key). Always Success.</summary>
public sealed class SetValue(string? name, string key, object? value) : Node(name)
{
    protected override NodeStatus Execute(BtContext context)
    {
        context.Write(key, value);
        return NodeStatus.Success;
    }

    public override string Describe() => $"{key} = {Blackboard.Format(value)}";
}
