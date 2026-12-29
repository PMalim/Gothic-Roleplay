using GothicRoleplay.Generation;

namespace GothicRoleplay.Players;

/// <summary>Turns a list of starting items into an inventory with the worn ones in their slots.</summary>
public static class StartKit
{
    private static readonly (string Prefix, string Slot)[] Slots =
    [
        ("ITAR_", "armor"), ("ITMW_", "melee"), ("ITRW_BOW", "ranged"), ("ITRW_CROSSBOW", "ranged"), ("ITRW_SLD", "ranged"), ("ITRW_MIL", "ranged"),
        ("ITBE_", "belt"), ("ITAM_", "amulet"), ("ITRI_", "ringLeft"),
    ];

    /// <summary>The slot an item is worn in, by its name in the game; null: it cannot be worn.</summary>
    public static string? SlotOf(string item) =>
        Slots.FirstOrDefault(slot => item.StartsWith(slot.Prefix, StringComparison.OrdinalIgnoreCase)).Slot;

    public static string For(StartItem item, bool isFemale) => isFemale && item.Female.Length > 0 ? item.Female : item.Item;

    public static PlayerInventory Of(IEnumerable<StartItem> kit, bool isFemale)
    {
        var items = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var gear = new Dictionary<string, string>();
        foreach (StartItem entry in kit)
        {
            string item = For(entry, isFemale).ToUpperInvariant();
            items[item] = items.GetValueOrDefault(item) + entry.Amount;
            if (entry.Wear && SlotOf(item) is { } slot)
            {
                gear[slot] = item;
            }
        }

        return new PlayerInventory(items, gear);
    }
}
