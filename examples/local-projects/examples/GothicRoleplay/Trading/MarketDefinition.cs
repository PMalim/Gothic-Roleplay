using System.Text.Json.Serialization;

namespace GothicRoleplay.Trading;

/// <summary>
/// One market, e.g. "Hilda's market": what is there and after what time bought goods return. A dialogue opens it with the
/// action "market".
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MarketDefinition
{
    /// <summary>Title of the trade window.</summary>
    public string Name { get; init; } = "";

    /// <summary>
    /// The full number of pieces returns this many real minutes after the first purchase, when an item has no time of its
    /// own.
    /// </summary>
    public int RestockMinutes { get; init; } = 60;

    /// <summary>Whether it buys things from players.</summary>
    public bool Buys { get; init; } = true;

    /// <summary>How many times more than others it pays for things of players, e.g. a fence.</summary>
    public double Pays { get; init; } = 1;

    /// <summary>A field (missions.json) whose good soil makes the food here cheaper; empty: none.</summary>
    public string Field { get; init; } = "";

    /// <summary>The community that owns it: a lost raid takes its goods, and it does not trade with those who owe it a fine.</summary>
    public string Community { get; init; } = "";

    // Filled in place, because a dictionary made by the reader would be case-sensitive.
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, MarketItem> Items { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public TimeSpan RestockOf(string item) => TimeSpan.FromMinutes(Items.GetValueOrDefault(item)?.Minutes ?? RestockMinutes);
}

/// <summary>Goods on a market.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MarketItem
{
    public int Amount { get; init; } = 1;

    /// <summary>Its own time of refilling in real minutes; null: like the whole market.</summary>
    public int? Minutes { get; init; }
}
