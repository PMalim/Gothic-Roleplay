namespace GothicRoleplay.Nodes;

/// <summary>Sheathes the weapon (peace after a fight). Always Success.</summary>
public sealed class Sheathe() : NpcNode(null)
{
    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (agent.WeaponMode == WeaponMode.None || agent.Npc is not { IsValid: true } npc) return NodeStatus.Success;
        if (agent.Hosted) { agent.Director.Commands.Prepare(agent); npc.RemoveWeapon(); }
        else npc.WeaponMode = WeaponMode.None;
        agent.WeaponMode = WeaponMode.None;
        return NodeStatus.Success;
    }
}
