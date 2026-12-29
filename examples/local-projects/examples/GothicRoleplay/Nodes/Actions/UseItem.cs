namespace GothicRoleplay.Nodes;

/// <summary>
/// Work with a tool: takes an item in hand and uses it for <c>duration</c> (rake ITMI_RAKE, broom ITMI_BROOM; the same
/// animations as in the routines of Gothic). Puts it away at the end or before the next action (<see
/// cref="NpcAgent.Tool"/>).
/// </summary>
public sealed class UseItem(ItemInstance item, int state, TimeSpan min, TimeSpan max) : NpcNode(null)
{
    private TimeSpan until, now;
    private bool started, applied;

    protected override void OnEnter(BtContext context) => started = applied = false;

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (!agent.IsAlive) return NodeStatus.Failure;
        now = context.Now;
        if (!started)
        {
            started = true;
            until = now + min + (max - min) * agent.Random.NextDouble();
        }
        if (now < until)
        {
            if (!agent.Hosted) { applied = false; agent.LeavePose(); }
            else if (!applied)
            {
                applied = true;
                agent.Director.Commands.Prepare(agent);
                agent.Director.Commands.UseItem(agent, item, state);
                agent.Tool = item;
            }
            return NodeStatus.Running;
        }
        if (agent.Hosted && agent.Tool == item) agent.Director.Commands.Prepare(agent); // puts it away now
        return NodeStatus.Success;
    }

    public override string Describe() => item.Value + (started ? Tr($", {Math.Max(0, (until - now).TotalSeconds):0} s left") : "");
}
