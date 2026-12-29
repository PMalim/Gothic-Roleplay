using GothicOnline;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

/// <summary>Gods, prayers and the gifts of faith, without a server.</summary>
internal static class FaithChecks
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckPrayers(check);
        CheckGifts(content, check);
        CheckShrines(content, check);
    }

    private static void CheckPrayers(Action<bool, string> check)
    {
        var rules = new LifeRules { Faith = new FaithRules { Most = 10, Gain = 4, PerDay = 2 } };
        var memory = new PlayerMemory();
        var life = new PlayerLife(memory, rules);
        check(life.God == "" && life.Faith == 0 && life.Pray(Now) == 0, "faith: nobody to pray to");

        life.Follow("GOD_INNOS", Now);
        check(life.Follows("god_innos") && life.Faith == 0, "faith: a fresh follower starts from zero");
        check(life.Pray(Now) == 4 && life.Pray(Now) == 4 && life.Pray(Now) == 0 && life.Faith == 8, "faith: only the first prayers of a day count");
        check(life.PrayersLeft(Now) == 0 && life.PrayersLeft(Now.AddDays(1)) == 2, "faith: the next day starts anew");
        check(life.Pray(Now.AddDays(1)) == 2 && life.Faith == 10, "faith: never above the limit");

        life.Follow("GOD_INNOS", Now);
        check(life.Faith == 10, "faith: following the same god again changes nothing");
        var restored = new PlayerMemory();
        restored.Restore(memory.Entries);
        var again = new PlayerLife(restored, rules);
        check(again.God == "GOD_INNOS" && again.Faith == 10, "faith: survives leaving the game");

        life.Follow("GOD_BELIAR", Now);
        check(life.Follows("GOD_BELIAR") && !life.Follows("GOD_INNOS") && life.Faith == 0, "faith: a new god means the old faith is lost");
        check(life.PrayersLeft(Now.AddDays(1)) == 1, "faith: changing the god does not give more prayers");
        life.Abandon();
        check(life.God == "" && life.Faith == 0, "faith: abandoned");
    }

    private static void CheckGifts(BehaviorContent content, Action<bool, string> check)
    {
        check(content.Life.Gods.Count == 3 && content.Life.Gods.Values.Select(god => god.Style).Distinct().Count() == 3, "faith: three gods, each with an own look");
        foreach ((string id, God god) in content.Life.Gods)
        {
            check(god.Perks.TrueForAll(perk => content.Items.Bonuses[perk.Bonus].Details().Length > 0), $"faith {id}: every gift does something");
            check(content.Items.Bonuses[god.Blessing] is { Harmful: false, Seconds: >= 60 }, $"faith {id}: a prayer brings a blessing");
        }

        var bonuses = new BonusSet
        {
            Lasting = [new BonusDefinition { Attributes = { [PlayerAttribute.Strength] = 5 }, DamageDealt = 10, DamageTaken = -10, HealthPerSecond = 1, StaminaPerSecond = 0.5 }],
        };
        check(bonuses.SumOf(PlayerAttribute.Strength) == 5 && bonuses.Dealt(100) == 110 && bonuses.Taken(100) == 90, "faith: gifts work next to bonuses");
        check(bonuses.Regenerate(TimeSpan.FromSeconds(3)).Health == 3 && bonuses.StaminaPerSecond == 0.5, "faith: gifts heal");
        bonuses.Clear();
        check(!bonuses.Expire(TimeSpan.FromDays(9)) && bonuses.SumOf(PlayerAttribute.Strength) == 5, "faith: neither time nor death takes the gifts");
    }

    private static void CheckShrines(BehaviorContent content, Action<bool, string> check)
    {
        WorldStationOf(content, 12698, 1608, -22202, "GOD_INNOS", check);
        WorldStationOf(content, 2570, -600, 5600, "GOD_BELIAR", check);
        check(content.Stations.Nearest("INNOS", new Position(0, 0, 0)) is null, "faith: no statue far away");
        foreach ((string id, God god) in content.Life.Gods)
        {
            bool hasStatue = content.Stations.Stations.Exists(station => god.Statues.Contains(station.Model, StringComparer.OrdinalIgnoreCase));
            check(hasStatue || content.Life.Spots.Values.Any(spot => spot.Kind == SpotKind.Shrine && spot.God == id), $"faith {id}: there is where to pray");
        }

        check(content.Stations.Stations.Where(station => station.Scheme == "INNOS")
            .All(station => content.Life.Gods.Values.Count(god => god.Statues.Contains(station.Model, StringComparer.OrdinalIgnoreCase)) == 1), "faith: every statue of the world has one god");
    }

    private static void WorldStationOf(BehaviorContent content, float x, float y, float z, string god, Action<bool, string> check) =>
        check(content.Stations.Nearest("INNOS", new Position(x, y, z)) is { } statue
            && content.Life.Gods[god].Statues.Contains(statue.Model, StringComparer.OrdinalIgnoreCase), $"faith: the statue at {x}, {z} belongs to {god}");
}
