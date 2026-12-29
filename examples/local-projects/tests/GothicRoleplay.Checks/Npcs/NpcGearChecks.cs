using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Nodes;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Dressing an NPC through the client that leads it.</summary>
internal static class NpcGearChecks
{
    public static void Run(CheckThat Check)
    {
        var gear = new NpcGear();
        var coat = new ItemInstance("ITAR_BAU_L");
        var axe = new ItemInstance("ITMW_1H_BAU_AXE");
        TimeSpan start = TimeSpan.FromSeconds(10);
        gear.Expect([coat, axe]);
        Check("gear: waits for a host", gear.IsWaiting && !gear.IsInProgress(start, 0));
        gear.BeginAttempt(start);
        gear.Queued(1, coat);
        gear.Queued(2, axe);
        Check("gear: in progress until the host answers", gear.IsInProgress(start, 2) && !gear.IsInProgress(start + TimeSpan.FromSeconds(5), 0));
        Check("gear: never repeated while the first command still waits", gear.IsInProgress(start + TimeSpan.FromSeconds(20), 1));
        Check("gear: a silent host does not hold the NPC forever", !gear.IsInProgress(start + TimeSpan.FromSeconds(31), 1) && gear.IsStuck(1) && !gear.IsStuck(0));
        gear.ActionFinished(7, true);
        gear.ActionFinished(1, true);
        gear.ActionFinished(2, false);
        Check("gear: a failed item is tried again", gear.Waiting.SequenceEqual([axe]) && gear.IsWaiting && !gear.IsInProgress(start, 0));
        gear.BeginAttempt(start);
        gear.Queued(3, axe);
        gear.BeginAttempt(start + TimeSpan.FromSeconds(5));
        gear.ActionFinished(3, true);
        Check("gear: a late answer from an earlier attempt counts", !gear.IsWaiting);
        gear.Expect([axe]);
        for (int attempt = 0; attempt <= NpcGear.MaxAttempts; attempt++) gear.BeginAttempt(start);
        Check("gear: gives up after a few attempts", !gear.IsWaiting);
        gear.Expect([coat]);
        gear.GiveUp();
        Check("gear: giving up lets the NPC think", !gear.IsWaiting);
        gear.Expect([coat]);
        gear.Worn(coat);
        Check("gear: worn items need nothing more", !gear.IsWaiting);
        Check("fight: without a weapon it strikes with the fists", DrawWeapon.IsReady(WeaponMode.Fists, WeaponMode.OneHandedSword) && DrawWeapon.IsReady(WeaponMode.Fists, WeaponMode.TwoHandedSword));
        Check("fight: an empty hand still draws", !DrawWeapon.IsReady(WeaponMode.None, WeaponMode.OneHandedSword) && !DrawWeapon.IsReady(WeaponMode.None, WeaponMode.Fists));
        Check("fight: a bow is not replaced by fists", !DrawWeapon.IsReady(WeaponMode.Fists, WeaponMode.Bow));
    }
}
