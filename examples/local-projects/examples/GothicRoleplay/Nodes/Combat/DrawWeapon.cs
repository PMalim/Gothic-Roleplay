namespace GothicRoleplay.Nodes;

/// <summary>
/// Draws its weapon (or <c>mode</c>). Animals (Fists without a weapon) enter the fight mode without an animation.
/// </summary>
public sealed class DrawWeapon(WeaponMode? mode) : NpcActionNode(null, TimeSpan.FromSeconds(3))
{
    private WeaponMode Wanted(NpcAgent agent) => mode ?? agent.Spec.Fight;

    /// <summary>
    /// The game draws the fists when no weapon is equipped. Waiting for the weapon then would mean drawing without end and
    /// never striking, so the character fights with what it has.
    /// </summary>
    public static bool IsReady(WeaponMode current, WeaponMode wanted) =>
        current == wanted || (current == WeaponMode.Fists && wanted is (WeaponMode.OneHandedSword or WeaponMode.TwoHandedSword));

    protected override bool AlreadyDone(NpcAgent agent, BtContext context)
    {
        WeaponMode wanted = Wanted(agent);
        if (IsReady(agent.WeaponMode, wanted)) return true;
        if (wanted == WeaponMode.Fists && agent.Spec.Melee is null && agent.Npc is { IsValid: true } npc)
        {
            // A beast fights with its own model's attacks: fist mode at once, no draw animation (it has none).
            npc.WeaponMode = WeaponMode.Fists;
            agent.WeaponMode = WeaponMode.Fists;
            return true;
        }
        return false;
    }

    protected override int Start(NpcAgent agent, BtContext context) => agent.Director.Commands.DrawWeapon(agent, Wanted(agent));

    protected override TimeSpan? Simulate(NpcAgent agent, BtContext context) => TimeSpan.FromMilliseconds(500);

    protected override NodeStatus SimulationDone(NpcAgent agent, BtContext context)
    {
        if (agent.Npc is { IsValid: true } npc) { npc.WeaponMode = Wanted(agent); agent.WeaponMode = Wanted(agent); }
        return NodeStatus.Success;
    }

    // Some characters report a failed draw although the weapon is out; the next check decides.
    protected override NodeStatus Finished(NpcAgent agent, BtContext context, bool success) => NodeStatus.Success;

    public override string Describe() => (mode ?? WeaponMode.None) == WeaponMode.None ? Tr("own weapon") : mode.ToString()!;
}
