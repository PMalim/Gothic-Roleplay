namespace GothicRoleplay.WorldData;

/// <summary>The day: routines of the game turned into steps and points.</summary>
public sealed partial class KhorinisMapper
{
    private const float SpotDistance = 1500;
    private const float SpotHeight = 400;
    private const float CrowdRadius = 110;
    private const float FurnitureRadius = 60;
    /// <summary>Places of the Seekers from late chapters of the game, not for residents.</summary>
    private const string DementorSpot = "DEMENTOR";

    /// <summary>
    /// A routine of the game → an activity from <see cref="GameWork"/> and the kind of freepoint it happens at.
    /// </summary>
    private static readonly Dictionary<string, (string Work, string? Spot)> Routines = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SLEEP"] = ("sleep", null),
        ["SIT_BENCH"] = ("bench", null),
        ["SIT_CHAIR"] = ("chair", null),
        ["SIT_THRONE"] = ("throne", null),
        ["SIT_CAMPFIRE"] = ("campfire", "CAMPFIRE"),
        ["COOK_STOVE"] = ("stove", null),
        ["COOK_CAULDRON"] = ("cauldron", null),
        ["SMITH_ANVIL"] = ("smith", null),
        ["SMITH_FIRE"] = ("smith", null),
        ["SMITH_COOL"] = ("smith", null),
        ["SMITH_SHARP"] = ("smith", null),
        ["READ_BOOKSTAND"] = ("read", null),
        ["SAW"] = ("saw", null),
        ["REPAIR_HUT"] = ("repair", null),
        ["STOMP_HERB"] = ("herbs", null),
        ["POTION_ALCHEMY"] = ("alchemy", null),
        ["SMOKE_WATERPIPE"] = ("waterpipe", null),
        ["PRAY_INNOS"] = ("shrine", null),
        ["PRAY_INNOS_FP"] = ("pray", "PRAY"),
        ["PREACH_VATRAS"] = ("preach", null),
        ["RAKE_FP"] = ("rake", "PICK"),
        ["PICK_FP"] = ("pick", "PICK"),
        ["SWEEP_FP"] = ("sweep", "SWEEP"),
        ["STAND_SWEEPING"] = ("sweep", "SWEEP"),
        ["PRACTICE_SWORD"] = ("practice", null),
        ["SMALLTALK"] = ("talk", "SMALLTALK"),
        // Stands exactly at the waypoint; the other ways of standing look for a free place near it.
        ["STAND_WP"] = ("stand", null),
        ["STAND_EATING"] = ("eat", "STAND"),
        ["STAND_DRINKING"] = ("drink", "STAND"),
        ["SMOKE_JOINT"] = ("drink", "STAND"),
        ["STAND_GUARDING"] = ("guard", "STAND"),
        ["GUARD_HAMMER"] = ("guard", "STAND"),
        ["GUARD_PASSAGE"] = ("guard", null),
        ["ANNOUNCE_HEROLD"] = ("preach", null),
        ["DANCE"] = ("dance", null),
        ["PLAY_LUTE"] = ("lute", "STAND"),
        ["PEE"] = ("pee", "PEE"),
    };

    private List<ResidentTask> CreateDay(IReadOnlyList<ScriptCall> calls, string insertPoint)
    {
        var day = new List<ResidentTask>();
        foreach (ScriptCall call in calls)
        {
            if (!call.Function.StartsWith("TA_", StringComparison.OrdinalIgnoreCase)
                || call.Arguments is not [int fromHour, int fromMinute, int toHour, int toMinute, string point])
            {
                continue;
            }

            (string work, string? spot) = Routines.GetValueOrDefault(call.Function[3..], ("stand", "STAND"));
            if (CreateTask(fromHour * 60 + fromMinute, toHour * 60 + toMinute, work, spot, point) is { } task)
            {
                Append(day, task);
            }
        }

        if (day.Count == 0 && CreateTask(0, 1440, "campfire", "CAMPFIRE", insertPoint) is { } idle)
        {
            day.Add(idle);
        }

        return day;
    }

    /// <summary>Several entries in a row at one place are one task (a smith changes tools every few minutes).</summary>
    private static void Append(List<ResidentTask> day, ResidentTask task)
    {
        if (day.Count > 0 && day[^1] is var last && last.To == task.From && ReferenceEquals(last.Do, task.Do)
            && MathF.Abs(last.X - task.X) + MathF.Abs(last.Z - task.Z) < 1000)
        {
            day[^1] = last with { To = task.To };
            return;
        }

        day.Add(task);
    }

    private ResidentTask? CreateTask(int from, int to, string work, string? spot, string point)
    {
        if (FindPoint(point) is not { } center)
        {
            return null;
        }

        WorldPoint place = (spot is null ? null : FreeSpot(center, spot, from, to)) ?? Stand(center, work, from, to);
        return new ResidentTask(
            from,
            to,
            GameWork.Find(work)!,
            place.Name,
            MathF.Round(place.X),
            MathF.Round(place.Y),
            MathF.Round(place.Z),
            MathF.Round(place.Angle));
    }

    private WorldPoint? FindPoint(string name) =>
        world.Waypoints.GetValueOrDefault(name)
        ?? world.Freepoints.FirstOrDefault(point => point.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The nearest freepoint of this kind that nobody uses at these hours.</summary>
    private WorldPoint? FreeSpot(WorldPoint center, string kind, int from, int to)
    {
        WorldPoint? spot = world.Freepoints
            .Where(point => point.Name.Contains(kind, StringComparison.OrdinalIgnoreCase)
                && !point.Name.Contains(DementorSpot, StringComparison.OrdinalIgnoreCase)
                && point.DistanceTo(center) <= SpotDistance
                && MathF.Abs(point.Y - center.Y) <= SpotHeight
                && IsFree(point.Name + At(point), from, to))
            .MinBy(point => point.DistanceTo(center));

        if (spot is not null)
        {
            Take(spot.Name + At(spot), from, to);
        }

        return spot;
    }

    /// <summary>A bare waypoint. The next ones at the same place stand beside it, so they do not walk into each other.</summary>
    private WorldPoint Stand(WorldPoint center, string work, int from, int to)
    {
        int crowd = 0;
        while (!IsFree($"{center.Name}/{crowd}", from, to))
        {
            crowd++;
        }

        Take($"{center.Name}/{crowd}", from, to);
        if (crowd == 0)
        {
            return center;
        }

        // Beds and chairs stand close together: the furniture itself separates the characters.
        float radius = work is "sleep" or "bench" or "chair" or "throne" ? FurnitureRadius : CrowdRadius;
        double angle = crowd * 2.4;
        return center with
        {
            X = center.X + (float)Math.Sin(angle) * radius,
            Z = center.Z + (float)Math.Cos(angle) * radius,
        };
    }

    private static string At(WorldPoint point) => $"@{point.X:0},{point.Z:0}";

    private bool IsFree(string place, int from, int to) =>
        !taken.TryGetValue(place, out var uses) || uses.TrueForAll(use => !Overlap(use.From, use.To, from, to));

    private void Take(string place, int from, int to)
    {
        if (!taken.TryGetValue(place, out var uses))
        {
            taken[place] = uses = [];
        }

        uses.Add((from, to));
    }

    private static bool Overlap(int from, int to, int otherFrom, int otherTo) =>
        IsWholeDay(from, to)
        || IsWholeDay(otherFrom, otherTo)
        || Schedule.InRange(from % 1440, otherFrom % 1440, otherTo % 1440)
        || Schedule.InRange(otherFrom % 1440, from % 1440, to % 1440);

    /// <summary>Gothic writes the whole day as a span with the same beginning and end.</summary>
    private static bool IsWholeDay(int from, int to) => from % 1440 == to % 1440;

    private static string PointOf(ScriptCall call) =>
        call.Function.StartsWith("TA_", StringComparison.OrdinalIgnoreCase) && call.Arguments is [.., string point] ? point : "";
}
