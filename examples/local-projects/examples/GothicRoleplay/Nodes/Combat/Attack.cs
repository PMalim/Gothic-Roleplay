namespace GothicRoleplay.Nodes;

/// <summary>
/// One strike or shot at the target (the G2O action npcAttackMelee / npcAttackRanged), the result comes from the host.
/// Without a host the fight is simulated: after a moment the target loses health by the character's strength (the director
/// counts deaths).
/// </summary>
public class Attack(TargetRef target, TimeSpan timeout, MeleeAttack? swing = null) : NpcActionNode(null, timeout)
{
    private static readonly MeleeAttack[] Swings = [MeleeAttack.Forward, MeleeAttack.Forward, MeleeAttack.Left, MeleeAttack.Right];
    protected Character? Victim { get; private set; }

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        Victim = target.Character(Agent(context), context);
    }

    protected override int Start(NpcAgent agent, BtContext context)
    {
        if (Victim is null) return -1;
        WeaponMode mode = agent.Spec.Fight;
        return mode is WeaponMode.Bow or WeaponMode.Crossbow
            ? agent.Director.Commands.AttackRanged(agent, Victim)
            : agent.Director.Commands.AttackMelee(agent, Victim, swing ?? Swings[agent.Random.Next(Swings.Length)]);
    }

    protected override NodeStatus? Check(NpcAgent agent, BtContext context) => agent.Director.IsAlive(Victim) ? null : NodeStatus.Success;

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => Victim is null ? null : TimeSpan.FromSeconds(1.2);

    protected override NodeStatus SimulationDone(NpcAgent agent, BtContext context)
    {
        if (Victim is not Npc npc || !npc.IsValid || agent.Director.AgentOf(npc) is not { IsAlive: true } other || other.Hosted) return NodeStatus.Failure;
        int damage = (int)Math.Max(1, agent.Spec.Resident.Strength * (0.5 + agent.Random.NextDouble() * 0.5));
        int health = Math.Max(0, other.Health - damage);
        other.Health = health;
        other.Attackers[agent.Npc!] = context.Now;
        other.Pursuit.Hit(agent.Npc!);
        agent.Pursuit.Hit(npc);
        try { npc.Health = health; } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
        if (health <= 0) agent.Director.Kill(other, agent, agent.Npc);
        return NodeStatus.Success;
    }

    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => NodeStatus.Success;

    public override string Describe() => target + (Note.Length > 0 ? ", " + Note : "");
}
