using System.Globalization;
using System.Text.Json.Nodes;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Characters.Day;

/// <summary>
/// Turns the routine of a character into branches of a tree, one per entry. Inserted by the node "Routine" (the tree
/// world.day).
/// </summary>
public static class DayTree
{
    /// <summary>Blackboard key with the number of the present entry.</summary>
    public const string TaskKey = "task";

    private const int NearEnough = 110;
    private const int CentimetersInMeter = 100;
    /// <summary>
    /// Busy with something else for at most this many seconds, it returns to the same step and not to the first.
    /// </summary>
    private const int ResumeSeconds = 300;
    /// <summary>How far from the place the nearest object may stand.</summary>
    private const int StillThere = 1200;
    /// <summary>The way through the whole city takes a few minutes.</summary>
    private const int LongWalk = 420;

    public static JsonObject Build(Resident resident) => Node("Selector", Tr("routine"), null, [.. resident.Day.Select(Task)]);

    private static JsonObject Task(ResidentTask task, int number)
    {
        IReadOnlyList<DayStep> steps = task.Steps;
        var nodes = new List<JsonObject> { Node("Compare", Tr("at this hour"), new() { ["key"] = TaskKey, ["op"] = "==", ["value"] = number }) };
        bool isOnlyWork = steps.Count(step => step.Thing is not null) <= 1;
        double farthest = StillThere + steps.Max(step => step.Wander ?? 0) * CentimetersInMeter;
        StepPlace? last = null;
        foreach (DayStep step in steps)
        {
            var place = step.At ?? new StepPlace { X = task.X, Y = task.Y, Z = task.Z, Angle = task.Angle };
            JsonObject work = Work(step, place, isOnlyWork);
            bool isElsewhere = place != last;
            if (isElsewhere)
            {
                work = Node("Sequence", null, null, Go(place), Try(Node("Face", null, new() { ["target"] = Point(ResidentTask.AheadOf(place.X, place.Y, place.Z, place.Angle)) })), work);
                last = place;
            }
            else
            {
                // Somebody could have led the character away in the middle of the task.
                work = Node("Sequence", null, null, Return(place, farthest), work);
            }

            if (step.Chance is { } percent)
            {
                // The walk belongs to the step, so after a step that may be left out nobody knows where the character stands.
                work = Node("Chance", null, new() { ["p"] = percent / 100 }, work);
                last = isElsewhere ? null : last;
            }

            nodes.Add(Try(work));
        }

        string hour = string.Create(CultureInfo.InvariantCulture, $"{task.From / 60 % 24:00}:{task.From % 60:00}");
        return Node("Sequence", task.Activity.Length > 0 ? $"{hour} {DayThings.NameOf(task.Activity)}" : hour, new() { ["resume"] = ResumeSeconds }, [.. nodes]);
    }

    private static JsonObject Return(StepPlace place, double farthest) => Node("Selector", Tr("is in place"), null,
        Node("InRange", null, new() { ["target"] = Point(new Position(place.X, place.Y, place.Z)), ["distance"] = farthest }),
        Go(place));

    private static JsonObject Chat() => Node("Selector", Tr("starts to talk"), null,
        Node("Sequence", Tr("to somebody nearby"), null,
            Node("Company", null),
            Node("Face", null, new() { ["target"] = "company" }),
            Node("Say", null, new() { ["lines"] = "$chat", ["seconds"] = 4 }),
            Node("Gesture", null, new() { ["anim"] = List(["T_DIALOGGESTURE_01", "T_DIALOGGESTURE_05", "T_DIALOGGESTURE_09", "T_DIALOGGESTURE_11"]), ["seconds"] = 3 }),
            Node("Wait", Tr("listens"), new() { ["seconds"] = new JsonArray(3, 5) })),
        Node("Chance", Tr("mutters to himself"), new() { ["p"] = 0.25 }, Node("Say", null, new() { ["lines"] = "$chat", ["seconds"] = 4 })));

    private static JsonObject Work(DayStep step, StepPlace place, bool isOnlyWork) => step switch
    {
        { Mob: { } mob } => Node("Selector", DayThings.NameOf(mob), null,
            Node("UseMob", null, new() { ["scheme"] = mob, ["state"] = step.State ?? 1, ["seconds"] = Time(step.Seconds, 60, 120) }),
            step.Otherwise is null && !isOnlyWork ? Node("Wait", Tr("cannot do it, goes on"), new() { ["seconds"] = 1 }) : Pose(step.Otherwise ?? DayThings.Standing, step.Seconds)),
        { Item: { } item } => Node("UseItem", null, new() { ["item"] = item, ["state"] = step.State ?? 1, ["seconds"] = Time(step.Seconds, 30, 60) }),
        { Pose: { } pose } => Pose(pose, step.Seconds),
        { Animation: { } animations } => Node("Gesture", null, new() { ["anim"] = List(animations), ["seconds"] = step.Seconds?.Average() ?? 4 }),
        { Wander: { } meters } => Node("Wander", null, new() { ["around"] = Point(new Position(place.X, place.Y, place.Z)), ["radius"] = meters * CentimetersInMeter, ["walk"] = true, ["timeout"] = 15 }),
        { Say: { } lines } => Node("Say", null, new() { ["lines"] = List(lines), ["seconds"] = 4 }),
        { Chat: not null } => Chat(),
        { DrawWeapon: not null } => Node("DrawWeapon", null),
        { Wait: { } time } => Node("Wait", null, new() { ["seconds"] = Time(time, 1, 1) }),
        _ => throw new InvalidDataException(Tr("empty routine step")),
    };

    private static JsonObject Go(StepPlace place) => Node("Selector", Tr("goes to the place"), null,
        Node("MoveTo", null, new() { ["target"] = Point(new Position(place.X, place.Y, place.Z)), ["walk"] = true, ["distance"] = NearEnough, ["timeout"] = LongWalk }),
        Node("Wait", Tr("did not get there, waits"), new() { ["seconds"] = new JsonArray(5, 10) }));

    /// <summary>Human poses share the pattern S_X, T_STAND_2_X, T_X_2_STAND.</summary>
    private static JsonObject Pose(string pose, List<double>? seconds)
    {
        string stem = pose[2..].ToUpperInvariant();
        return Node("Animate", DayThings.NameOf(pose), new()
        {
            ["enter"] = $"T_STAND_2_{stem}",
            ["loop"] = $"S_{stem}",
            ["exit"] = DayThings.ExitOf(pose),
            ["seconds"] = Time(seconds, 60, 120),
        });
    }

    private static JsonArray Time(List<double>? seconds, double from, double to) => new(seconds?[0] ?? from, seconds?[^1] ?? to);

    private static JsonArray List(IEnumerable<string> texts) => new([.. texts.Select(text => (JsonNode)text)]);

    private static string Point(Position place) => string.Create(CultureInfo.InvariantCulture, $"point:{place.X:0},{place.Y:0},{place.Z:0}");

    /// <summary>One failed step does not stop the others.</summary>
    private static JsonObject Try(JsonObject node) => Node("Succeeder", null, null, node);

    private static JsonObject Node(string type, string? name, JsonObject? args = null, params JsonObject[] children)
    {
        JsonObject node = args ?? [];
        node["type"] = type;
        if (name is not null)
        {
            node["name"] = name;
        }

        if (children.Length > 0)
        {
            node["children"] = new JsonArray([.. children]);
        }

        return node;
    }
}
