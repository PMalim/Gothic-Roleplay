namespace GothicRoleplay.Nodes;

/// <summary>
/// Between strikes: circles facing the opponent and answers their swing with a dodge or a parry. Led by the host
/// (npc/movement/actions/guard-steps.nut), because only it sees the swing in time. Ends after a dodge, after the time or when the target
/// goes away.
/// </summary>
public sealed class HoldGuard(TargetRef target, TimeSpan min, TimeSpan max, float distance, int? reaction) : NpcActionNode(null, max + TimeSpan.FromSeconds(3))
{
    private Character? enemy;

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        enemy = target.Character(Agent(context), context);
    }

    protected override int Start(NpcAgent agent, BtContext context) =>
        enemy is null ? -1 : agent.Director.Commands.Guard(agent, enemy, agent.Contact.Extend(enemy, distance, context.Now), TimeFor(agent), reaction ?? AgentDirector.ReactionOf(agent.Spec.Resident.Skill));

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => enemy is null ? null : TimeFor(agent);

    protected override NodeStatus? Check(NpcAgent agent, BtContext context) => agent.Director.IsAlive(enemy) ? null : NodeStatus.Success;

    private TimeSpan TimeFor(NpcAgent agent) => min + (max - min) * agent.Random.NextDouble();

    public override string Describe() => target.ToString();
}
