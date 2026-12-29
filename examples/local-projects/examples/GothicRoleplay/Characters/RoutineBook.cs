using System.Text.Json.Serialization;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Characters;

/// <summary>
/// A ready day without places: hours and steps. The panel loads it into the sheet of a character, whose places stay its own.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class Routine
{
    public string Name { get; init; } = "";
    public List<RoutineTask> Day { get; init; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RoutineTask
{
    public string From { get; init; } = "00:00";
    public string To { get; init; } = "24:00";
    /// <summary>What it does then, step by step. Steps without places, because those belong to the character.</summary>
    public List<DayStep> Do { get; init; } = [];
}

/// <summary>behaviors/routines.json.</summary>
public sealed class RoutineBook
{
    public const string FileName = "routines.json";

    public Dictionary<string, Routine> Routines { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public static RoutineBook Load(ContentSet content)
    {
        RoutineBook book = BlockBook.Read<RoutineBook>(content, FileName);
        foreach ((string id, Routine routine) in book.Routines)
        {
            if (routine.Name.Length == 0 || routine.Day.Count == 0)
            {
                throw new InvalidDataException(Tr($"{FileName}, '{id}': a routine needs a name and at least one entry in 'day'"));
            }

            foreach (RoutineTask task in routine.Day)
            {
                try
                {
                    Schedule.ParseMinutes(task.From);
                    Schedule.ParseMinutes(task.To);
                    DayCheck.Demand($"{task.From}-{task.To}", task.Do);
                }
                catch (Exception error) when (error is FormatException or InvalidDataException)
                {
                    throw new InvalidDataException(Tr($"{FileName}, '{id}': {error.Message}"), error);
                }
            }
        }

        return book;
    }
}
