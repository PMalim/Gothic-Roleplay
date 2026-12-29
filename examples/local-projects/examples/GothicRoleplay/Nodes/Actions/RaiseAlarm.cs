namespace GothicRoleplay.Nodes;

/// <summary>Raises the alarm on the blackboard of the world (global.alarm = position of the threat); guards run there.</summary>
public sealed class RaiseAlarm(TargetRef about) : NpcNode(null)
{
    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        Position at = about.Position(agent, context) ?? agent.Position;
        context.Global.Set("alarm", at);
        context.Global.Set("alarm.at", context.Now);
        context.Global.Set("alarm.by", agent.Name);
        return NodeStatus.Success;
    }

    public override string Describe() => about.ToString();
}
