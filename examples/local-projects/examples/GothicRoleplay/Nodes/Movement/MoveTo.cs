namespace GothicRoleplay.Nodes;

/// <summary>
/// Walks or runs to the goal (a position, a character, a place). The hosting client counts the route over waypoints.
/// </summary>
public sealed class MoveTo(TargetRef target, float distance, bool walk, bool route, TimeSpan timeout) : RouteNode(timeout)
{
    private Position? goal;

    protected override bool AlreadyDone(NpcAgent agent, BtContext context)
    {
        goal = target.Position(agent, context);
        return goal is { } g && g.DistanceTo(agent.Position).Centimeters <= distance;
    }

    protected override int Start(NpcAgent agent, BtContext context) =>
        goal is { } g ? route ? Go(agent, g, distance, walk) : agent.Director.Commands.Goto(agent, g, distance, walk, false, Timeout) : -1;

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) =>
        goal is null ? null : TimeSpan.Zero;

    protected override NodeStatus? SimulateStep(NpcAgent agent, BtContext context) =>
        goal is { } g ? WalkUnseen(agent, context, g, distance, walk) : NodeStatus.Failure;

    public override string Describe() => (walk ? Tr($"{target}, walks") : Tr($"{target}, runs")) + (Note.Length > 0 ? ", " + Note : "");
}
