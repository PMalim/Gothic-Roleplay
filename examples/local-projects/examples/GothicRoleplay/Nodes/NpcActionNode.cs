namespace GothicRoleplay.Nodes;

/// <summary>
/// A leaf with an action of an NPC. With a host: orders a G2O action (gets its id) and runs until the host reports the
/// result (onNpcActionFinished); true is Success, no result within <c>timeout</c> is Failure. Without a host (no player
/// nearby): the simulated version <see cref="Simulate"/>, and a walk moves the NPC step by step (<see
/// cref="SimulateStep"/>). Aborting the branch clears the queue.
/// </summary>
public abstract class NpcActionNode(string? name, TimeSpan timeout) : NpcNode(name)
{
    private int action = -1;
    private TimeSpan since;
    private TimeSpan? simulatedUntil;
    protected TimeSpan Timeout { get; } = timeout;
    /// <summary>After this time the action is interrupted.</summary>
    protected virtual TimeSpan Limit => Timeout;
    /// <summary>Result of <see cref="Start"/>: not yet, try in the next step.</summary>
    protected const int Later = -2;
    protected string Note { get; set; } = "";

    /// <summary>
    /// Orders the action (the agent has a host and the queue is clear); id of the action, or −1 when it is impossible.
    /// </summary>
    protected abstract int Start(NpcAgent agent, BtContext context);

    /// <summary>Ready without an action (e.g. it is in place already); checked before the start.</summary>
    protected virtual bool AlreadyDone(NpcAgent agent, BtContext context) => false;

    /// <summary>Time of the simulated version (without a host); null: impossible (Failure).</summary>
    protected virtual TimeSpan? Simulate(NpcAgent agent, BtContext context) => null;

    /// <summary>
    /// A step of the simulation when the leaf itself knows when it is done (e.g. a walk); null: the time from <see
    /// cref="Simulate"/> just passes.
    /// </summary>
    protected virtual NodeStatus? SimulateStep(NpcAgent agent, BtContext context) => null;

    /// <summary>The end of the simulation: apply its effect (e.g. damage).</summary>
    protected virtual NodeStatus SimulationDone(NpcAgent agent, BtContext context) => NodeStatus.Success;

    /// <summary>During the action: an early end (e.g. the target disappeared) or null.</summary>
    protected virtual NodeStatus? Check(NpcAgent agent, BtContext context) => null;

    protected virtual NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => success ? NodeStatus.Success : NodeStatus.Failure;

    protected override void OnEnter(BtContext context)
    {
        action = -1;
        simulatedUntil = null;
        Note = "";
    }

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (!agent.IsAlive) return NodeStatus.Failure;
        if (action < 0 && simulatedUntil is null)
        {
            if (AlreadyDone(agent, context)) return NodeStatus.Success;
            if (agent.Hosted)
            {
                agent.Director.Commands.Prepare(agent);
                action = Start(agent, context);
                if (action == Later) { agent.Wake = true; return NodeStatus.Running; }
                if (action < 0) return NodeStatus.Failure;
                agent.CurrentAction = action;
                since = context.Now;
                return NodeStatus.Running;
            }
            if (Simulate(agent, context) is not { } duration) return NodeStatus.Failure;
            simulatedUntil = context.Now + duration;
            Note = Tr("simulation");
            return NodeStatus.Running;
        }
        if (simulatedUntil is { } until)
        {
            if (agent.Hosted) { simulatedUntil = null; return NodeStatus.Running; } // a player came: do it for real from the next tick
            if (SimulateStep(agent, context) is { } step)
            {
                if (step != NodeStatus.Running) simulatedUntil = null;
                return step;
            }
            if (context.Now < until) return NodeStatus.Running;
            simulatedUntil = null;
            return SimulationDone(agent, context);
        }
        if (Check(agent, context) is { } early) { Cancel(agent); return early; }
        if (agent.TakeFinished(action, out bool success))
        {
            if (agent.CurrentAction == action) agent.CurrentAction = null;
            action = -1;
            return Finished(agent, context, success);
        }
        if (!agent.Hosted) { Cancel(agent); return NodeStatus.Failure; }   // the host left: re-plan (simulated next time)
        if (context.Now - since > Limit) { Note = Tr("time limit"); Cancel(agent); return NodeStatus.Failure; }
        return NodeStatus.Running;
    }

    protected override void OnAbort(BtContext context)
    {
        simulatedUntil = null;
        if (action >= 0) Cancel(Agent(context));
    }

    private void Cancel(NpcAgent agent)
    {
        // Only if nothing newer replaced it (a new action already cleared the queue when it started).
        if (agent.CurrentAction == action && agent.Npc is { IsValid: true } npc)
        {
            try { npc.Actions.Clear(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
            agent.CurrentAction = null;
        }
        action = -1;
    }

    public override string Describe() => Note;
}
