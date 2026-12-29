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
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Conditions of riding.</summary>
internal static class RidingChecks
{
    public static void Run(CheckThat Check)
    {
        TimeSpan clock = TimeSpan.Zero;
        Check("One rider per horse and one horse per rider", RideRules.Available(false,false)
            && !RideRules.Available(true,false) && !RideRules.Available(false,true));
        Check("Riding accepts only saddled horse templates", new[] {"LAB_HORSE", "LAB_HORSE_WHITE", "LAB_HORSE_GREY", "LAB_HORSE_CHESTNUT"}.All(RideRules.Horse)
            && !RideRules.Horse("LAB_WEREWOLF") && !RideRules.Horse("WOLF"));
        Check("Riding requires a nearby saddle on this floor", RideRules.Near(new(0,100,0), new(120,135,0))
            && !RideRules.Near(new(0,100,0), new(0,330,0)) && !RideRules.Near(new(0,100,0), new(270,135,0)));
        Check("Riding rejects mount or dismount requests disguised as a gait",
            !RideRules.CanChange(8,1,clock,clock) && !RideRules.CanChange(9,1,clock,clock) && !RideRules.CanChange(255,1,clock,clock));
        Check("A leap cannot be interrupted or chained before landing",
            RideRules.CanChange(5,3,clock,clock) && !RideRules.CanChange(6,5,clock,clock) && !RideRules.CanChange(7,1,clock,RideRules.Duration(5))
            && RideRules.Duration(5)==RideRules.Duration(6) && RideRules.Duration(7).TotalMilliseconds==1200);
        Check("The horse jumps from any gait and lands before the next one", new byte[] {1, 2, 3, 4}.All(gait => RideRules.CanChange(RideRules.Jump, gait, clock, clock))
            && !RideRules.CanChange(RideRules.Jump, RideRules.Jump, clock, clock) && !RideRules.CanChange(RideRules.Jump, 8, clock, clock)
            && !RideRules.CanChange(3, RideRules.Jump, clock, clock) && RideRules.Duration(RideRules.Jump).TotalMilliseconds == 1240);
        Check("A running horse is not thrown back", !RideRules.NeedsCorrection(140, TimeSpan.Zero) && RideRules.NeedsCorrection(260, TimeSpan.Zero)
            && RideRules.NeedsCorrection(30, RideRules.Rest) && !RideRules.NeedsCorrection(15, RideRules.Rest));
        Position ahead = new(0, 0, 1), here = new(0, 100, 0);
        Check("A blow in passing goes to the side of the enemy", RideRules.SideOf(here, ahead, RideRules.Beside(here, ahead), 0, RideRules.RightSide) == RideRules.LeftSide
            && RideRules.SideOf(here, ahead, new(120, 100, 90), -9, RideRules.LeftSide) == RideRules.RightSide
            && RideRules.SideOf(here, ahead, new(10, 100, 200), 0, RideRules.LeftSide) == RideRules.LeftSide);
        Check("Without an enemy the blow follows the turn", RideRules.SideOf(here, ahead, null, 5, RideRules.LeftSide) == RideRules.RightSide
            && RideRules.SideOf(here, ahead, null, -5, RideRules.RightSide) == RideRules.LeftSide && RideRules.SideOf(here, ahead, null, 0, RideRules.LeftSide) == RideRules.LeftSide);
        Check("The rider dismounts to the left", RideRules.Beside(new(0,100,0),new(0,0,1)).X==-83);
    }
}
