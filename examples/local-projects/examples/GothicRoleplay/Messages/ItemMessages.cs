using GothicOnline.Network;

namespace GothicRoleplay;

[Message(11)]
public sealed record InventoryDropMessage(string Item, int Amount);

/// <summary>Client → server: use an item from items.json. The same tool for the second time: put it away.</summary>
[Message(23)]
public sealed record ItemUseMessage(string Item);

/// <summary>
/// Items used through the server. Lines: rows "text|value" for the card, separated by new lines. First: a new list starts.
/// Titles: our name instead of the game's (empty: no change). Usable: something happens after use; other entries change only
/// the name, price or numbers. Values: our worth in gold (-1: as in the game).
/// </summary>
[Message(24)]
public sealed record ItemCatalogMessage(bool First, string[] Items, string[] Titles, string[] Lines, int[] Health, int[] Mana, bool[] Usable, int[] Values);

/// <summary>The player took an item out to use it (empty Item: put it away). Hand: 0 none, 1 left, 2 right. Lasting: work that goes on until the player moves.</summary>
[Message(25)]
public sealed record ItemUseStateMessage(int Player, string Item, byte Hand, bool Lasting);

/// <summary>Client → server: the player moves, so the work with a tool or at a station ends at once.</summary>
[Message(65)]
public sealed record ItemStopMessage();

/// <summary>
/// All working bonuses of the player, after every change. Items: the item a bonus started from, whose model is shown next to
/// it; empty: a sign from Icons (names from BonusIcon). Parts: "sign|value|1 when good", separated by new lines. Millis: how
/// long they still last.
/// </summary>
[Message(26)]
public sealed record BonusesMessage(string[] Items, string[] Icons, string[] Names, string[] Parts, int[] Millis, byte[] Stacks, bool[] Harmful);

/// <summary>A visual effect on a player: for Millis ms, until further notice, or (0) its end.</summary>
[Message(27)]
public sealed record VisualMessage(int Player, string Effect, int Millis)
{
    public const int UntilRemoved = -1;
}

/// <summary>
/// The player works on a field: its soil (0-100), the pace of growing (100: ordinary) and the round of work that ends in Left
/// of Round ms. An empty Title: the work ends.
/// </summary>
[Message(64)]
public sealed record FieldSoilMessage(string Title, byte Soil, short Growth, int Left, int Round);

[Message(28)]
public sealed record SoundMessage(int Player, string Sound);
