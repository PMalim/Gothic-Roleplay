using GothicRoleplay.WorldData;

namespace GothicRoleplay.Items.Gear;

/// <summary>How much strength or dexterity one needs so that the game allows wearing these things.</summary>
public static class GearNeeds
{
    /// <summary>The higher of the game's requirement and ours counts, because the client may check both.</summary>
    public static int Of(
        PlayerAttribute attribute,
        IEnumerable<string> items,
        IReadOnlyDictionary<string, ItemInfo> game,
        GearBook ours) =>
        items
            .SelectMany(item => new[] { game.GetValueOrDefault(item)?.Gear, ours.Find(item)?.Ours })
            .OfType<GearStats>()
            .Select(stats => stats.Requires.GetValueOrDefault(attribute))
            .DefaultIfEmpty(0)
            .Max();
}
