namespace GothicRoleplay.Players;

/// <summary>
/// Items with their amounts and which of them are equipped (slot → item, names of slots: <see cref="GearSlots"/>).
/// </summary>
public sealed record PlayerInventory(IReadOnlyDictionary<string, int> Items, IReadOnlyDictionary<string, string> Gear);
