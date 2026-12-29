using System.Text.Json.Serialization;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay.WorldData;

/// <summary>Kind of an item by the game.</summary>
public enum ItemKind
{
    Other,
    MeleeWeapon,
    RangedWeapon,
    Ammunition,
    Armor,
    Rune,
    Scroll,
    Jewelry,
    Potion,
    Food,
    Plant,
    Trophy,
    Document,
    Key,
}

/// <summary>An item from the game.</summary>
/// <param name="Value">Price from the game; 0: nobody trades it.</param>
/// <param name="Facts">Description from the game, one line of it each.</param>
/// <param name="Gear">Numbers from the game, if it is equipped.</param>
public sealed record ItemInfo(string Name, int Value, ItemKind Kind = ItemKind.Other, IReadOnlyList<string>? Facts = null, GearStats? Gear = null)
{
    [JsonIgnore]
    public bool HasPrice => Value > 0;

    /// <summary>Equipped from the inventory: a weapon, armour, a rune, a scroll or a jewel.</summary>
    [JsonIgnore]
    public bool IsWorn => IsWornKind(Kind);

    public static bool IsWornKind(ItemKind kind) =>
        kind is ItemKind.MeleeWeapon or ItemKind.RangedWeapon or ItemKind.Ammunition or ItemKind.Armor or ItemKind.Rune or ItemKind.Scroll or ItemKind.Jewelry;
}
