using GothicRoleplay.Characters.Day;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Storage;

/// <summary>
/// Former names of activities ("cookFarm") → routine steps. Needed only by entries saved before a routine had steps.
/// </summary>
public static class OldActivities
{
    private static readonly (float X, float Y, float Z)[] Rows = [(13974, 1850, -16600), (14170, 1850, -16990), (14090, 1875, -17200), (13890, 1850, -17110), (13740, 1840, -17300), (13420, 1780, -17390)];
    private static readonly (float X, float Y, float Z)[] Yard = [(13608, 1754, -15601), (14233, 1699, -15275), (14491, 1646, -14570), (14926, 1789, -15914), (15094, 1844, -16217), (15240, 1844, -16482)];
    private static readonly (float X, float Y, float Z)[] Herbs = [(15796, 1885, -16580), (15636, 1885, -16874), (15469, 1885, -17036)];
    private static readonly (float X, float Y, float Z)[] Kitchen = [(14121, 1642, -13403), (14547, 1642, -14239)];
    private static readonly StepPlace Campfire = new() { X = 15958, Y = 1955, Z = -14328, Angle = 270 };

    private static readonly Dictionary<string, List<DayStep>> OnLobartsFarm = new(StringComparer.Ordinal)
    {
        ["rakeField"] = [.. Around(Rows, GameWork.Item("ITMI_RAKE", 25, 45)), Say(75, Tr("Oh, my back hurts."), Tr("Just this one row..."), Tr("These weeds grow faster than the turnips."))],
        ["sweepFarm"] = [.. Around(Yard, GameWork.Item("ITMI_BROOM", 25, 45)), Say(75, Tr("I sweep and sweep, and they bring mud in again anyway."), Tr("Lobart likes things tidy."), Tr("Where does all this straw come from?"))],
        ["herbsFarm"] = [.. Around(Herbs, Pick), Say(50, Tr("This will do for the soup."), Tr("A good crop this year.")), GameWork.Wait(3, 7)],
        ["cookFarm"] =
        [
            GameWork.Mob("STOVE", 40, 70, "S_WASH"),
            Say(35, Tr("A little more salt..."), Tr("The soup will not cook itself."), Tr("Who has been eating the meat again?"), Tr("It will be ready soon!")),
            .. Around(Kitchen, Pick),
        ],
        ["farmEvening"] =
        [
            GameWork.Pose(DayThings.Standing, 60, 120),
            new DayStep { Animation = ["T_DIALOGGESTURE_01", "T_DIALOGGESTURE_05", "T_YES", "T_DONTKNOW"], Seconds = [3] },
            GameWork.Chat(40),
            GameWork.Pose(DayThings.Sitting, 180, 300) with { At = Campfire },
            GameWork.Chat(40) with { At = Campfire },
        ],
    };

    private static DayStep Pick => new() { Animation = ["T_PLUNDER"], Seconds = [4] };

    public static List<DayStep>? Steps(string activity) => OnLobartsFarm.GetValueOrDefault(activity) ?? GameWork.Find(activity);

    /// <summary>What the character uses then; conditions ask about it this way.</summary>
    public static string? ThingOf(string activity) => Steps(activity) is { } steps ? new ResidentTask(0, 0, steps, "", 0, 0, 0, 0).Activity : null;

    private static DayStep Say(double chance, params string[] lines) => new() { Say = [.. lines], Chance = chance };

    /// <summary>The same in several places one after another; the character looks where it did not come from.</summary>
    private static IEnumerable<DayStep> Around((float X, float Y, float Z)[] places, DayStep work) => places.Select((place, i) =>
    {
        var before = places[(i + places.Length - 1) % places.Length];
        double angle = (Math.Atan2(place.X - before.X, place.Z - before.Z) * 180 / Math.PI + 360) % 360;
        return work with { At = new StepPlace { X = place.X, Y = place.Y, Z = place.Z, Angle = (float)Math.Round(angle) } };
    });
}
