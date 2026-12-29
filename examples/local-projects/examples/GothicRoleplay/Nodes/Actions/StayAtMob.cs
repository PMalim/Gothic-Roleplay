namespace GothicRoleplay.Nodes;

/// <summary>
/// Takes the nearest object of the world (a bed, a chair, a stove) for <c>duration</c> and gets up. Failure when the host
/// reports it is impossible (taken or too far); the tree may then play an ordinary animation.
/// </summary>
public sealed class StayAtMob(string scheme, int state, TimeSpan min, TimeSpan max) : NpcNode(null)
{
    private TimeSpan until, now;
    private bool started, applied;
    private int action = -1;

    protected override void OnEnter(BtContext context)
    {
        started = applied = false;
        action = -1;
    }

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
        if (action >= 0 && agent.TakeFinished(action, out bool success))
        {
            if (agent.CurrentAction == action) agent.CurrentAction = null;
            action = -1;
            if (!success) { agent.Mob = null; return NodeStatus.Failure; }
        }
        if (now < until)
        {
            if (!agent.Hosted) { applied = false; action = -1; agent.LeavePose(); }
            else if (!applied)
            {
                applied = true;
                agent.Director.Commands.Prepare(agent);
                agent.CurrentAction = action = agent.Director.Commands.UseMob(agent, scheme, state);
                agent.Mob = scheme;
            }
            return NodeStatus.Running;
        }
        if (agent.Hosted && agent.Mob == scheme) agent.Director.Commands.Prepare(agent); // stands up now
        return NodeStatus.Success;
    }

    public override string Describe() => scheme + (started ? Tr($", {Math.Max(0, (until - now).TotalSeconds):0} s left") : "");
}
