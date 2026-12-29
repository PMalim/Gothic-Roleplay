using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Players;
using GothicRoleplay.Relations;

/// <summary>Rest in a bed and the bonus it gives.</summary>
static class BedChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        var rules = new BedRules();
        check("Bed: friends may rest", rules.Welcomes(new Standing(0, Attitude.Friend)));
        check("Bed: good reputation is enough", rules.Welcomes(new Standing(20, Attitude.Neutral)) && !rules.Welcomes(new Standing(19, Attitude.Neutral)));
        check("Bed: enemies may not", !rules.Welcomes(new Standing(50, Attitude.Hostile)) && !rules.Welcomes(new Standing(50, Attitude.Cold)));

        var rest = new BedRest(new Position(0, 0, 0), TimeSpan.FromSeconds(12));
        check("Bed: getting up breaks the rest", !rest.IsBroken(new Position(100, 0, 0)) && rest.IsBroken(new Position(200, 0, 0)));

        BonusDefinition? rested = content.Items.Bonuses.GetValueOrDefault(content.Settings.Bed.Bonus);
        check("Bed: the bonus exists and gives stamina", rested is { StaminaPerSecond: > 0, Harmful: false } && rested.Details().Contains("/s"));
        var bonuses = new BonusSet();
        bonuses.Add("BONUS_RESTED", rested!, "", rested!.Seconds, TimeSpan.Zero);
        bonuses.Add("BONUS_RESTED", rested, "", rested.Seconds, TimeSpan.FromSeconds(30));
        check("Bed: the second rest only renews the bonus", bonuses.Active.Count == 1 && bonuses.StaminaPerSecond == rested.StaminaPerSecond);
        bonuses.Expire(TimeSpan.FromSeconds(31 + rested.Seconds));
        check("Bed: the bonus ends", bonuses.StaminaPerSecond == 0);

        int onFarm = content.Stations.Stations.Count(station => station.Scheme == "BEDHIGH"
            && Territories.Find(content.Settings.Communities, new Position(station.X, station.Y, station.Z)) == "FAC_LOBART");
        check($"Bed: {onFarm} beds on Lobart's farm", onFarm > 0);
    }
}
