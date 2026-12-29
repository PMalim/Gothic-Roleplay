namespace GothicRoleplay.Trading;

/// <summary>
/// What lies on a market now. Remembers only differences from the list: an item somebody bought or sold returns to the
/// number from the list after its time, counted from the first change. So a change of the list in the panel works at once.
/// After a restart of the server everything is full.
/// </summary>
public sealed class MarketStock
{
    private readonly record struct Shelf(int Amount, TimeSpan ChangedAt);

    private readonly Dictionary<string, Shelf> shelves = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<KeyValuePair<string, int>> Goods(MarketDefinition market, TimeSpan now) => market.Items.Keys
        .Union(shelves.Keys, StringComparer.OrdinalIgnoreCase)
        .Select(item => KeyValuePair.Create(item, AmountOf(item, market, now)))
        .Where(item => item.Value > 0)
        .OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase);

    public int AmountOf(string item, MarketDefinition market, TimeSpan now) =>
        Changed(item, market, now)?.Amount ?? market.Items.GetValueOrDefault(item)?.Amount ?? 0;

    /// <summary>How much is left until it is refilled; null: the shelf holds as much as the list.</summary>
    public TimeSpan? RestockIn(string item, MarketDefinition market, TimeSpan now) =>
        Changed(item, market, now) is { } shelf ? shelf.ChangedAt + market.RestockOf(item) - now : null;

    public void Add(string item, int amount, MarketDefinition market, TimeSpan now) =>
        shelves[item] = new Shelf(AmountOf(item, market, now) + amount, Changed(item, market, now)?.ChangedAt ?? now);

    public bool TryTake(string item, int amount, MarketDefinition market, TimeSpan now)
    {
        if (amount <= 0 || amount > AmountOf(item, market, now))
        {
            return false;
        }

        Add(item, -amount, market, now);
        return true;
    }

    /// <summary>A shelf whose time has passed is the same as an untouched one.</summary>
    private Shelf? Changed(string item, MarketDefinition market, TimeSpan now) =>
        shelves.TryGetValue(item, out Shelf shelf) && now < shelf.ChangedAt + market.RestockOf(item) ? shelf : null;
}
