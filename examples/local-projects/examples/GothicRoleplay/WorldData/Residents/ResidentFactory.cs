using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.WorldData;

/// <summary>Turns the sheet of a resident into a character ready for the world.</summary>
public static class ResidentFactory
{
    private const int ToolAmount = 50;
    private const int LargestShift = 15;

    public static NpcSpec Create(Resident resident, BlockBook blocks) => new()
    {
        Resident = resident,
        Items = ToolsFor(resident, blocks),
        ScheduleShift = resident.IsBeast ? 0 : StableHash(resident.Key) % (LargestShift + 1),
        Home = resident.Day[0].Position,
    };

    private static Dictionary<ItemInstance, int> ToolsFor(Resident resident, BlockBook blocks) => resident.Day
        .SelectMany(task => task.Steps.SelectMany(DayThings.ItemsFor))
        .Concat(resident.Behaviors.SelectMany(behavior => behavior.Do ?? blocks.Find(behavior.Block ?? "")?.Do ?? []).Select(step => step.UseItem).OfType<string>())
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToDictionary(item => new ItemInstance(item), _ => ToolAmount);

    /// <summary>Not GetHashCode: it is different in every process, and a character should get up at the same minute after a restart.</summary>
    private static int StableHash(string text)
    {
        unchecked
        {
            int hash = 23;
            foreach (char sign in text)
            {
                hash = hash * 31 + sign;
            }

            return hash;
        }
    }
}
