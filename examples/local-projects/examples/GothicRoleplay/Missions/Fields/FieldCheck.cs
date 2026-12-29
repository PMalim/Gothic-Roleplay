using GothicRoleplay.WorldData;

namespace GothicRoleplay.Missions;

/// <summary>Fields where nothing grows back, because no worker has work there in their routine.</summary>
public static class FieldCheck
{
    public static IEnumerable<string> Warnings(MissionBook book, IReadOnlyCollection<Resident> residents) => book.Fields
        .Where(field => field.Value.NeedsWorkers && !WorkersOf(field.Value, residents).Any())
        .Select(field => Tr($"Nothing will grow back on the field '{field.Key}': none of its workers has a place there in the routine."));

    /// <summary>Who ever works on this field according to their routine.</summary>
    public static IEnumerable<Resident> WorkersOf(ItemField field, IEnumerable<Resident> residents) => residents.Where(resident =>
        field.IsWorker(resident.Key, resident.Profession, resident.Faction)
        && resident.Day.Any(task => !task.IsSleep && field.Covers(task.Position)));
}
