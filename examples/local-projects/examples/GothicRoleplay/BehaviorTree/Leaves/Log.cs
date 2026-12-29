namespace GothicRoleplay.BehaviorTree;

/// <summary>An entry in the server log (tree diagnostics). Always Success.</summary>
public sealed class Log(string? name, string text, Action<string> sink) : Node(name)
{
    protected override NodeStatus Execute(BtContext context)
    {
        sink(text);
        return NodeStatus.Success;
    }

    public override string Describe() => text;
}
