namespace GothicRoleplay.Nodes;

/// <summary>
/// Interaction with the nearest object of the world (bench, cauldron, anvil…): the G2O action npcUseClosestMob.
/// </summary>
public sealed class UseMob(string scheme, int state, TimeSpan timeout) : NpcActionNode(null, timeout)
{
    protected override int Start(NpcAgent agent, BtContext context) => agent.Director.Commands.UseMob(agent, scheme, state);
    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => TimeSpan.FromSeconds(2);
    public override string Describe() => $"{scheme} → {state}";
}
