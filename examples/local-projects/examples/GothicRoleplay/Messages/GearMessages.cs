using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Equipped items with changed numbers. First: a new list starts. Damage and Protection: for the card in the inventory.
/// Needs: requirements "attribute number:value" separated by semicolons (numbers from PlayerAttribute). ManaSymbols and
/// Mana: the constant of the game scripts with the cost of the spell and its new value; empty: no change.
/// </summary>
[Message(53)]
public sealed record GearMessage(bool First, string[] Items, int[] Damage, int[] Protection, string[] Needs, string[] ManaSymbols, int[] Mana);
