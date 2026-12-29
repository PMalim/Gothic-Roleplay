using System.Globalization;

namespace GothicRoleplay.WorldData;

/// <summary>Reads what lies in a chest of the game, e.g. "ITMI_GOLD:50;ITPO_HEALTH_01".</summary>
internal static class ChestContents
{
    /// <summary>Keys, writings and things that work forever. A chest fills up again, so nobody may get them over and over.</summary>
    private static readonly string[] Unique = ["ITKE_", "ITSE_", "ITWR_", "ITRU_", "ITRI_", "ITAM_", "ITPO_PERM", "ITMI_RUNEBLANK"];
    private const string LockPick = "ITKE_LOCKPICK";
    private const string MissionPart = "_MIS";

    public static Dictionary<string, int> Read(string text)
    {
        var items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string entry in text.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = entry.Split(':', StringSplitOptions.TrimEntries);
            string item = parts[0].ToUpperInvariant();
            bool hasAmount = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _);
            int amount = hasAmount ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 1;
            if (amount > 0 && !IsUnique(item))
            {
                items[item] = items.GetValueOrDefault(item) + amount;
            }
        }

        return items;
    }

    private static bool IsUnique(string item) => item != LockPick
        && (item.Contains(MissionPart, StringComparison.Ordinal) || Unique.Any(start => item.StartsWith(start, StringComparison.Ordinal)));
}
