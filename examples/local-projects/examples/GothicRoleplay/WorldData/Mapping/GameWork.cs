using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.WorldData;

/// <summary>
/// Activities from the routines of the game (TA_…) written as steps. Used by mapping Khorinis and by the change from the old
/// form.
/// </summary>
public static class GameWork
{
    private static readonly List<string> Gestures = ["T_DIALOGGESTURE_01", "T_DIALOGGESTURE_05", "T_DIALOGGESTURE_09"];

    /// <summary>Lists are shared, so the same work is always the same object.</summary>
    private static readonly Dictionary<string, List<DayStep>> Work = new(StringComparer.OrdinalIgnoreCase)
    {
        ["stand"] = [Pose(DayThings.Standing, 40, 120)],
        ["guard"] = [Pose("S_HGUARD", 60, 180)],
        ["talk"] = [new() { Animation = [.. Gestures, "T_DIALOGGESTURE_11", "T_YES", "T_NO", "T_DONTKNOW"], Seconds = [3] }, Chat(12), Wait(3, 8)],
        ["sleep"] = [Mob("BEDHIGH", 3600, 3600, DayThings.Sleeping)],
        ["bench"] = [Chat(15), Mob("BENCH", 120, 300, DayThings.Sitting)],
        ["chair"] = [Chat(15), Mob("CHAIR", 120, 300, DayThings.Sitting)],
        ["throne"] = [Chat(15), Mob("THRONE", 120, 300, DayThings.Sitting)],
        ["campfire"] = [Chat(20), Pose(DayThings.Sitting, 60, 180)],
        ["eat"] = [Item("ITFO_APPLE", 20, 40), Wait(5, 15)],
        ["drink"] = [Item("ITFO_BOOZE", 20, 40), Wait(5, 15)],
        ["read"] = [Mob("BOOK", 60, 180)],
        ["stove"] = [Mob("STOVE", 60, 120)],
        ["cauldron"] = [Mob("CAULDRON", 60, 120)],
        ["smith"] = [Mob("BSFIRE", 20, 40), Mob("BSANVIL", 60, 120), Mob("BSCOOL", 10, 20), Mob("BSSHARP", 30, 60)],
        ["saw"] = [Mob("BAUMSAEGE", 60, 120)],
        ["repair"] = [Mob("REPAIR", 60, 120)],
        ["herbs"] = [Mob("HERB", 60, 120)],
        ["alchemy"] = [Mob("LAB", 60, 120)],
        ["waterpipe"] = [Mob("SMOKE", 60, 180, DayThings.Sitting)],
        ["shrine"] = [Mob("INNOS", 30, 90, DayThings.Praying)],
        ["pray"] = [Pose(DayThings.Praying, 30, 90)],
        ["preach"] = [new() { Animation = Gestures, Seconds = [4] }, Chat(25), Wait(4, 10)],
        ["rake"] = [Item("ITMI_RAKE", 30, 60), new() { Wander = 2.5 }],
        ["pick"] = [new() { Animation = ["T_PLUNDER"], Seconds = [4] }, Wait(2, 5), new() { Wander = 2.5 }],
        ["sweep"] = [Item("ITMI_BROOM", 30, 60), Wait(2, 6)],
        ["practice"] = [new() { DrawWeapon = true }, new() { Animation = ["T_1HSFREE"], Seconds = [6] }, Wait(1, 3)],
        ["dance"] = [new() { Animation = ["T_DANCE_01", "T_DANCE_02", "T_DANCE_03", "T_DANCE_04"], Seconds = [8] }],
        ["lute"] = [Item("ITMI_LUTE", 60, 120)],
        ["pee"] = [Pose("S_PEE", 10, 10)],
    };

    public static List<DayStep>? Find(string activity) => Work.GetValueOrDefault(activity);

    internal static DayStep Mob(string scheme, double from, double to, string? otherwise = null) => new() { Mob = scheme, Seconds = [from, to], Otherwise = otherwise };

    internal static DayStep Item(string item, double from, double to) => new() { Item = item, Seconds = [from, to] };

    internal static DayStep Pose(string pose, double from, double to) => new() { Pose = pose, Seconds = [from, to] };

    internal static DayStep Chat(double chance) => new() { Chat = true, Chance = chance };

    internal static DayStep Wait(double from, double to) => new() { Wait = [from, to] };
}
