using GothicOnline.Api;

namespace GothicRoleplay.Players;

/// <summary>Slots of equipped items: reading them from a character and equipping from the save.</summary>
public static class GearSlots
{
    private const string Spell = "spell";
    private const int SpellSlots = 7;

    public static IReadOnlyDictionary<string, string> Read(Equipment equipment)
    {
        var gear = new Dictionary<string, string>();
        Add("armor", equipment.Armor);
        Add("helmet", equipment.Helmet);
        Add("melee", equipment.MeleeWeapon);
        Add("shield", equipment.Shield);
        Add("ranged", equipment.RangedWeapon);
        Add("belt", equipment.Belt);
        Add("amulet", equipment.Amulet);
        Add("ringLeft", equipment.GetRing(Hand.Left));
        Add("ringRight", equipment.GetRing(Hand.Right));
        for (int slot = 0; slot < SpellSlots; slot++)
        {
            Add(Spell + slot, equipment.GetSpell(slot));
        }

        return gear;

        void Add(string slot, ItemInstance? item)
        {
            if (item is { } worn)
            {
                gear[slot] = worn.Value;
            }
        }
    }

    /// <summary>Equips only what the player has. Scrolls and runes return under the same keys.</summary>
    public static void PutOn(Player player, PlayerInventory inventory)
    {
        foreach ((string slot, string item) in inventory.Gear.OrderBy(gear => gear.Key, StringComparer.Ordinal))
        {
            if (inventory.Items.GetValueOrDefault(item) <= 0)
            {
                continue;
            }

            if (slot.StartsWith(Spell, StringComparison.Ordinal))
            {
                player.Inventory.Equip(new ItemInstance(item), int.Parse(slot[Spell.Length..], System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                player.Inventory.Equip(new ItemInstance(item));
            }
        }
    }
}
