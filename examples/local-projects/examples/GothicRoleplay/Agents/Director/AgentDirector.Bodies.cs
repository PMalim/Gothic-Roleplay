using GothicOnline.Api;
using GothicRoleplay.Items;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay.Agents;

/// <summary>The body of an NPC in G2O: look, weapons, armour and items.</summary>
public sealed partial class AgentDirector
{
    private void CreateNpc(NpcAgent agent)
    {
        NpcSpec spec = agent.Spec;
        Npc npc;
        if (fallen.Contains(agent.Key))
        {
            agent.State = AgentState.Dead;
            agent.DiedAt = now;
            return;
        }

        agent.Task = spec.Resident.TaskAt(MinuteFor(agent));
        Position start = agent.Task?.Position ?? spec.Home;
        PlayerVisual? look = HumanLook(spec.Instance);
        if (spec.Resident.Look is { } own) look = own.Over(look);
        try { npc = server.Npcs.Create(spec.Name.Length > 0 ? Ascii(spec.Name) : spec.Label, look is null ? spec.Instance : NpcInstance.Hero); }
        catch (Exception error) when (error is GothicApiException or ArgumentException or InvalidOperationException)
        {
            Log($"Could not create {spec.Name} ({spec.Instance.Value}): {error.Message}");
            agent.State = AgentState.Dead;
            agent.DiedAt = now;
            return;
        }
        try
        {
            npc.World = new WorldName(Content.Settings.World);
            npc.SetRespawnDelay(null); // the director owns respawning
            npc.MaxHealth = Math.Max(1, spec.Resident.Health);
            npc.Health = npc.MaxHealth;
            npc.Strength = Math.Max(spec.Resident.Strength, NeedOf(PlayerAttribute.Strength, spec));
            npc.Dexterity = NeedOf(PlayerAttribute.Dexterity, spec);
            GiveGear(npc, spec);
            if (look is not null) Dress(npc, spec, look);
            agent.Gear.Expect(GearOf(spec));
            agent.OutfitKnownBy = null;
            npc.Position = start;
            npc.SetAngle(new Angle(agent.Task?.Angle ?? agent.Random.Next(360)), false);
            npc.Spawn();
            if (look is not null && npc.Visual != look) npc.SetVisual(look, spec.Armor);
            if (spec.Fight == WeaponMode.Fists && spec.Melee is null) npc.WeaponMode = WeaponMode.None;
        }
        catch (Exception error) when (error is GothicApiException or ArgumentException or ObjectDisposedException)
        {
            Log($"Error while creating {spec.Name}: {error.Message}");
        }
        agent.Npc = npc;
        agent.State = AgentState.Alive;
        agent.Position = start;
        agent.Health = agent.MaxHealth = spec.Resident.Health;
        agent.ResetActions();
        agent.Attackers.Clear();
        agent.Pursuit.Clear();
        agent.Post.Clear();
        agent.PreviewUntil = TimeSpan.Zero;
        agent.LastNeedsUpdate = now;
        agent.NextThink = now + TimeSpan.FromMilliseconds(agent.Random.Next(50, 400));
        byNpc[npc] = agent;
        // Needs start somewhere in the lower half, so the village does not eat all at once.
        foreach (string need in spec.Resident.Needs.Keys)
            if (!agent.Board.Has("need." + need)) agent.Board.Set("need." + need, Math.Round(agent.Random.NextDouble() * 0.5, 2));
        PostTask(agent);
        BuildTree(agent);
    }

    private void Dress(Npc npc, NpcSpec spec, PlayerVisual look)
    {
        // The armor given with the look shows at once; wearing it for real waits for a host (AgentDirector.Gear.cs).
        npc.SetVisual(look, spec.Armor);
        WorldData.Resident? model = spec.Resident.IsCustom ? spec.Resident : Content.Khorinis.OfInstance(spec.Instance.Value);
        if (model is not { } original)
        {
            return;
        }

        npc.Fatness = original.Fatness;
        if (original.Overlay.Length > 0)
        {
            npc.ApplyOverlay(new MdsName(original.Overlay));
        }
    }

    /// <summary>Without it the game refuses to equip a weapon, for example a sword that needs dexterity.</summary>
    private int NeedOf(PlayerAttribute attribute, NpcSpec spec) =>
        GearNeeds.Of(attribute, GearOf(spec).Select(item => item.Value), Content.Khorinis.Items, Content.Gear);

    private static void GiveGear(Npc npc, NpcSpec spec)
    {
        if (spec.Melee is { } melee)
        {
            WeaponSkill skill = spec.Fight == WeaponMode.TwoHandedSword ? WeaponSkill.TwoHanded : WeaponSkill.OneHanded;
            npc.SetWeaponSkill(skill, new Proficiency(Math.Clamp(spec.Resident.Skill, 0, 100)));
            npc.Inventory.Give(melee);
        }
        if (spec.Armor is { } armor)
        {
            npc.Inventory.Give(armor);
        }
        foreach ((ItemInstance item, int amount) in spec.Items) npc.Inventory.Give(item, amount);
    }

    private void DestroyNpc(NpcAgent agent)
    {
        if (agent.Npc is { } npc)
        {
            byNpc.Remove(npc);
            try { if (npc.IsValid) npc.Destroy(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
        }
        agent.Npc = null;
    }

    private void Respawn(NpcAgent agent)
    {
        DestroyNpc(agent);
        agent.Board.Clear();
        CreateNpc(agent);
    }
}
