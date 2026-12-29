using GothicOnline.Api;

namespace GothicRoleplay.Agents;

/// <summary>
/// Putting on clothes and weapons. An NPC dresses first and thinks later, because a tree clears the action queue.
/// </summary>
public sealed partial class AgentDirector
{
    private static ItemInstance[] GearOf(NpcSpec spec) =>
        [.. new[] { spec.Armor, spec.Melee }.OfType<ItemInstance>()];

    /// <summary>
    /// An equip order that comes twice undresses the NPC and still reports success, so only the client of the host sees that.
    /// It gets the outfit after all orders and watches over it from then on.
    /// </summary>
    private void TellOutfit(NpcAgent agent)
    {
        if (agent.Host == agent.OutfitKnownBy)
        {
            return;
        }

        agent.OutfitKnownBy = agent.Host;
        if (agent.Host is not { } host || (agent.Spec.Armor is null && agent.Spec.Melee is null))
        {
            return;
        }

        try
        {
            string armor = agent.Spec.Armor?.Value ?? "";
            string weapon = agent.Spec.Melee?.Value ?? "";
            server.Network.Send(host, new NpcOutfitMessage(agent.Npc!.Id.Value, armor, weapon));
        }
        catch (Exception error) when (error is GothicApiException or ObjectDisposedException)
        {
            agent.OutfitKnownBy = null;
        }
    }

    /// <summary>True when the host is just equipping this character and the tree has to wait.</summary>
    private bool IsDressing(NpcAgent agent)
    {
        NpcGear gear = agent.Gear;
        if (!agent.Hosted || !gear.IsWaiting || agent.WeaponMode != WeaponMode.None)
        {
            return false;
        }

        if (gear.IsInProgress(now, agent.QueuedActions))
        {
            return true;
        }

        if (gear.IsStuck(agent.QueuedActions))
        {
            gear.GiveUp();
            Log($"{agent.Name}: the host does not react to equipping {string.Join(", ", gear.Waiting.Select(item => item.Value))}.");
            return false;
        }

        try
        {
            Equipment worn = agent.Npc!.Equipment;
            foreach (ItemInstance item in new[] { worn.Armor, worn.MeleeWeapon, worn.RangedWeapon }.OfType<ItemInstance>())
            {
                gear.Worn(item);
            }

            gear.BeginAttempt(now);
            if (gear.Attempts > NpcGear.MaxAttempts)
            {
                Log($"{agent.Name}: the host did not equip {string.Join(", ", gear.Waiting.Select(item => item.Value))}.");
                return false;
            }

            foreach (ItemInstance item in gear.Waiting)
            {
                agent.Npc.Inventory.Equip(item);
                gear.Queued(agent.Npc.Actions.LastId.Value, item);
            }
        }
        catch (Exception error) when (error is GothicApiException or ArgumentException or ObjectDisposedException)
        {
            Log($"Error while dressing {agent.Name}: {error.Message}");
            return false;
        }

        return gear.Waiting.Count > 0;
    }
}
