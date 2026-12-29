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
using static ItemBench;

/// <summary>Timed bonuses, attributes and cooldowns.</summary>
internal static class BonusChecks
{
    public static void Run(CheckThat Check)
    {
        var bonuses = new BonusSet();
        var beer = new BonusDefinition { Name = "Piwo", Seconds = 60, Stacking = BonusStacking.Stack, MaxStacks = 3, Harmful = true, Attributes = new() { [PlayerAttribute.Strength] = 3 }, DamageTaken = -5, DamageDealt = 10 };
        for (int i = 0; i < 5; i++) bonuses.Add("beer", beer, "ITFO_BEER", 60, At(i));
        Check("Bonus: stacks up to the limit", bonuses.Active.Single().Stacks == 3 && bonuses.SumOf(PlayerAttribute.Strength) == 9 && bonuses.SumOf(PlayerAttribute.Bow) == 0);
        Check("Bonus: parts with icons", string.Join(' ', beer.Parts(3)) == "Strength|+9|1 Weapon|+30%|1 Shield|-15%|1" && beer.Details() == "Strength +3, Damage dealt +10%, Damage taken -5%");
        Check("Bonus: a harmful part", new BonusDefinition { HealthPerSecond = -3 }.Parts().Single().ToString() == "Health|-3/s|0");
        Check("Bonus: chosen icon", beer.ShownIcon == BonusIcon.Strength && (beer with { Icon = BonusIcon.Drink }).ShownIcon == BonusIcon.Drink && new BonusDefinition().ShownIcon == BonusIcon.Spark);
        Check("Bonus: damage", bonuses.Dealt(100) == 130 && bonuses.Taken(100) == 85);
        var meal = new BonusDefinition { Name = "Obiad", Seconds = 10, Stacking = BonusStacking.Extend, HealthPerSecond = 0.5 };
        bonuses.Add("meal", meal, "ITFO_STEW", 10, At(0));
        bonuses.Add("MEAL", meal, "ITFO_STEW", 10, At(5));
        Check("Bonus: extends", bonuses.Active.Single(b => b.Key == "meal").EndsAt == At(20));
        int healed = 0;
        for (int i = 0; i < 100; i++) healed += bonuses.Regenerate(At(0.1)).Health;
        Check("Bonus: regenerates whole points", healed is 4 or 5, healed.ToString());
        Check("Bonus: expires", !bonuses.Expire(At(19)) && bonuses.Expire(At(20)) && bonuses.Active.Single().Key == "beer");
        var run = new BonusDefinition { Name = "Bieg", Seconds = 5, Overlay = "HumanS_Sprint.mds" };
        bonuses.Add("run", run, "ITPO_SPEED", 300, At(20));
        bonuses.Add("run", run, "ITPL_SPEED_HERB_01", 15, At(21));
        Check("Bonus: a short dose keeps the long one", bonuses.Active.Single(b => b.Key == "run").EndsAt == At(320));
        Check("Bonus: cure ends only the harmful", bonuses.End(null) && bonuses.Active.Single().Key == "run" && !bonuses.End("beer"));
        Check("Bonus: overlay", bonuses.Overlays.SetEquals(["HUMANS_SPRINT.MDS"]));
        Check("Bonus: death clears", bonuses.Clear() && !bonuses.Clear() && bonuses.Overlays.Count == 0);
        bonuses.Add("weak", new BonusDefinition { Name = "Tarcza", Seconds = 5, DamageTaken = -150 }, "X", 5, At(0));
        Check("Bonus: damage never heals", bonuses.Taken(50) == 0);

        var sheet = new PlayerSheet(PlayerAttributes.All.ToDictionary(a => a, _ => 10));
        sheet.Bonuses.Add("beer", beer, "ITFO_BEER", 60, At(0));
        var raisedForGood = new Dictionary<PlayerAttribute, int> { [PlayerAttribute.Strength] = 5, [PlayerAttribute.MagicLevel] = 3, [PlayerAttribute.Bow] = 95 };
        Check("Sheet: base, raised and bonus", sheet.ValueOf(PlayerAttribute.Strength, raisedForGood) == 18);
        Check("Sheet: limits of the game", sheet.ValueOf(PlayerAttribute.MagicLevel, raisedForGood) == 6 && sheet.ValueOf(PlayerAttribute.Bow, raisedForGood) == 100);
        sheet.StartCooldown("Zioło", 30, At(10));
        sheet.StartCooldown("nic", 0, At(10));
        Check("Sheet: cooldown", sheet.WaitFor("zioło", At(15)) == At(25) && sheet.WaitFor("zioło", At(40)) == TimeSpan.Zero && sheet.WaitFor("nic", At(10)) == TimeSpan.Zero);
    }
}
