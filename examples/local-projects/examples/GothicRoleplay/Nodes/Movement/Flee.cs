namespace GothicRoleplay.Nodes;

/// <summary>Flight from the target to a safe distance.</summary>
public sealed class Flee(TargetRef from, float distance, TimeSpan timeout) : NpcActionNode(null, timeout)
{
    private Position? threat;

    protected override bool AlreadyDone(NpcAgent agent, BtContext context)
    {
        threat = from.Position(agent, context);
        return threat is null || threat.Value.DistanceTo(agent.Position).Centimeters >= distance;
    }

    protected override int Start(NpcAgent agent, BtContext context) => agent.Director.Commands.Flee(agent, threat!.Value, distance, Timeout);

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => TimeSpan.FromSeconds(3);

    // Fled as far as it could: the tree re-checks the danger anyway.
    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => NodeStatus.Success;

    public override string Describe() => Tr($"from {from}, for {distance:0} cm");
}
