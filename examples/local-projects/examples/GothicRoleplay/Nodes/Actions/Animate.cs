namespace GothicRoleplay.Nodes;

/// <summary>
/// A pose with an animation: entry (e.g. T_STAND_2_SIT), loop (S_SIT) for <c>duration</c>, exit (T_SIT_2_STAND). The exit
/// plays at the end or, when the branch is aborted, before the next action of the NPC (<see cref="NpcAgent.Posture"/>).
/// </summary>
public sealed class Animate(string? enter, string? loop, string? exit, TimeSpan min, TimeSpan max) : NpcNode(null)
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
            until = context.Now + min + (max - min) * agent.Random.NextDouble();
        }
        if (context.Now < until)
        {
            // A player can come in the middle (or leave): the pose starts when there is a host to play it.
            if (!agent.Hosted) { applied = false; agent.LeavePose(); }
            else if (!applied)
            {
                applied = true;
                NpcCommands commands = agent.Director.Commands;
                commands.Prepare(agent);
                if (enter is not null) commands.Animate(agent, enter);
                if (loop is not null) commands.Animate(agent, loop);
                agent.Posture = exit;
            }
            return NodeStatus.Running;
        }
        if (agent.Hosted && agent.Posture is not null && agent.Posture == exit) agent.Director.Commands.Prepare(agent); // plays the exit now
        else if (agent.Posture == exit) agent.Posture = null;
        return NodeStatus.Success;
    }

    public override string Describe() => (loop ?? enter ?? "") + (started ? Tr($", {Math.Max(0, (until - now).TotalSeconds):0} s left") : "");
}
