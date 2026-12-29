namespace GothicRoleplay.Nodes;

/// <summary>A chase after a character up to striking distance (the result true: has caught up).</summary>
public sealed class Chase(TargetRef target, float distance, bool walk, TimeSpan timeout) : RouteNode(timeout)
{
    private static readonly TimeSpan Replan = TimeSpan.FromMilliseconds(700);
    private Character? victim;
    private bool isBeast;
    private Position? routedTo;          // where the present route on the grid leads; null = runs straight to the target
    private TimeSpan entered, planned;

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        NpcAgent agent = Agent(context);
        entered = context.Now;
        routedTo = null;
        isBeast = agent.Director.IsBeast(target.Character(agent, context));
    }

    protected override bool AlreadyDone(NpcAgent agent, BtContext context)
    {
        victim = target.Character(agent, context);
        return victim is not null && agent.Director.PositionOf(victim) is { } at && at.DistanceTo(agent.Position).Centimeters <= Near(agent, context);
    }

    /// <summary>Next to a big body its centre is still far away.</summary>
    private float Near(NpcAgent agent, BtContext context) => agent.Contact.Extend(victim, distance, context.Now);

    protected override int Start(NpcAgent agent, BtContext context) =>
        Begin(agent, context);

    // Close and straight ahead: directly to the target, which the client sees every frame. From behind an obstacle: by a
    // route, refreshed when the target runs away.
    private int Begin(NpcAgent agent, BtContext context)
    {
        if (victim is null || agent.Director.PositionOf(victim) is not { } at || context.Now - entered > Timeout) return -1;
        planned = context.Now;
        routedTo = null;
        if (agent.Director.Nav.Clear(agent.Position, at) is null || Tries == 0 && agent.Director.Nav.Clear(agent.Position, at) is true)
            return agent.Director.Commands.Chase(agent, victim, Near(agent, context), walk, Timeout);
        int action = Go(agent, at, Near(agent, context), walk);
        if (Route is not null) routedTo = at;
        return action;
    }

    protected override NodeStatus? Check(NpcAgent agent, BtContext context)
    {
        if (victim is null || !agent.Director.IsAlive(victim)) return NodeStatus.Failure;
        if (context.Now - entered > Timeout) return NodeStatus.Failure;
        if (isBeast && agent.Director.PositionOf(victim) is { } body
            && agent.Contact.Push(victim, body.DistanceTo(agent.Position).Centimeters, body, context.Now)) return NodeStatus.Success;
        if (context.Now - planned < Replan || agent.Director.PositionOf(victim) is not { } at || agent.Director.Nav.Clear(agent.Position, at) is not { } clear) return null;
        bool stale = routedTo is { } goal ? clear && Tries == 0 || Nav.NavRouter.Flat(goal, at) > Math.Max(150, Nav.NavRouter.Flat(agent.Position, at) * 0.25f) : !clear;
        return stale ? Again(agent) : null;
    }

    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success)
    {
        // Blocked on a straight line: the next try goes by a route on the grid.
        if (!success && routedTo is null && Tries == 0 && agent.Director.Nav.Clear(agent.Position, agent.Position) is true) { Tries = 1; return Again(agent); }
        if (success && routedTo is not null && !AlreadyDone(agent, context)) return Again(agent);
        return base.Finished(agent, context, success);
    }

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => victim is null ? null : TimeSpan.Zero;

    // Without a host it runs step by step too: it never appears suddenly next to the target.
    protected override NodeStatus? SimulateStep(NpcAgent agent, BtContext context)
    {
        if (victim is null || agent.Director.PositionOf(victim) is not { } at || context.Now - entered > Timeout) return NodeStatus.Failure;
        NodeStatus status = WalkUnseen(agent, context, at, distance, walk);
        return status == NodeStatus.Success && !AlreadyDone(agent, context) ? NodeStatus.Failure : status;
    }

    public override string Describe() => Tr($"{target}, up to {distance:0} cm") + (Note.Length > 0 ? ", " + Note : "");
}
