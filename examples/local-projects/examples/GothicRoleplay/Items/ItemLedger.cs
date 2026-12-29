namespace GothicRoleplay;

/// <summary>
/// Items the server gave the player or the player picked up. The server counts the use of items from items.json itself, but
/// G2O says nothing about arrows shot or picklocks broken, so those may stay here though the player no longer has them.
/// </summary>
internal sealed class ItemLedger
{
    private readonly Dictionary<string, int> granted = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>An item, the change and how many there are now.</summary>
    public event Action<string, int, int>? Changed;

    public IEnumerable<string> Items => granted.Where(item => item.Value > 0).Select(item => item.Key);

    public int AmountOf(string item) => granted.GetValueOrDefault(item);

    public bool Has(IReadOnlyDictionary<string, int> needs, int times = 1) =>
        needs.All(need => AmountOf(need.Key) >= (long)need.Value * times);

    /// <summary>Takes everything or nothing.</summary>
    public bool TryTakeAll(IReadOnlyDictionary<string, int> needs)
    {
        if (!Has(needs))
        {
            return false;
        }

        foreach ((string item, int amount) in needs)
        {
            TryTake(item, amount);
        }

        return true;
    }

    public void Add(string item, int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        granted[item] = granted.GetValueOrDefault(item) + amount;
        Changed?.Invoke(item, amount, granted[item]);
    }

    public bool TryTake(string item, int amount)
    {
        int available = granted.GetValueOrDefault(item);
        if (amount <= 0 || amount > available)
        {
            return false;
        }

        granted[item] = available - amount;
        Changed?.Invoke(item, -amount, granted[item]);
        return true;
    }
}
