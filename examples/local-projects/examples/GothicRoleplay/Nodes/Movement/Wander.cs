namespace GothicRoleplay.Nodes;

/// <summary>
/// A walk to a random point within a radius of the middle (without a host it stands for a while: it does not know the
/// terrain, so it does not teleport).
/// </summary>
public sealed class Wander(TargetRef around, float radius, bool walk, TimeSpan timeout) : RouteNode(timeout)
{
    protected override int Start(NpcAgent agent, BtContext context)
    {
        Position center = around.Position(agent, context) ?? agent.Position;
        if (agent.Director.Nav.RandomNear(agent.Position, center, radius, agent.Random) is { } spot) return Go(agent, spot, 80, walk, waypoints: false);
        double angle = agent.Random.NextDouble() * 2 * Math.PI, r = radius * Math.Sqrt(agent.Random.NextDouble());
        var point = new Position(center.X + (float)(Math.Sin(angle) * r), center.Y, center.Z + (float)(Math.Cos(angle) * r));
        return agent.Director.Commands.Goto(agent, point, 80, walk, route: false, Timeout);
    }

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => TimeSpan.FromSeconds(3 + agent.Random.NextDouble() * 4);

    // A wander that bumped into something has still wandered.
    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => NodeStatus.Success;

    public override string Describe() => Tr($"around {around}, r {radius:0}");
}
