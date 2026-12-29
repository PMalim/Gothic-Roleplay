namespace GothicRoleplay.Life;

/// <summary>Who has a house or a stall, and until when.</summary>
public sealed record Lease(string Place, string OwnerKey, string Owner, DateTimeOffset Until);

/// <summary>Houses and stalls of players and the prices of their goods. Logic only, without the server and the database.</summary>
public sealed class LeaseBook
{
    private readonly Dictionary<string, Lease> leases = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, int>> prices = [];

    /// <summary>Names of places in the database.</summary>
    public static string OfHouse(string id) => $"house/{id}";

    public static string OfStall(string id) => $"stall/{id}";

    /// <summary>Goods and earned gold of a seller. They stay theirs when the stall goes to somebody else.</summary>
    public static string GoodsOf(string player) => $"goods/{player}";

    public static string ChestOf(string house, string player) => $"house/{house}/{player}";

    /// <summary>Null: nobody has it now.</summary>
    public Lease? Of(string place, DateTimeOffset now) =>
        leases.TryGetValue(place, out Lease? lease) && lease.Until > now ? lease : null;

    /// <param name="kind">The beginning of the name of a place, e.g. "stall/".</param>
    public Lease? OwnedBy(string player, string kind, DateTimeOffset now) => leases.Values.FirstOrDefault(lease =>
        lease.OwnerKey == player && lease.Until > now && lease.Place.StartsWith(kind, StringComparison.OrdinalIgnoreCase));

    public void Restore(Lease lease) => leases[lease.Place] = lease;

    /// <summary>Taken for the first time or for longer, but not beyond <paramref name="most"/> from now.</summary>
    /// <returns>Null: it belongs to somebody else, or it is already paid for as long as possible.</returns>
    public Lease? Extend(string place, string player, string name, TimeSpan time, TimeSpan most, DateTimeOffset now)
    {
        Lease? current = Of(place, now);
        if (current is not null && current.OwnerKey != player)
        {
            return null;
        }

        DateTimeOffset until = (current?.Until ?? now) + time;
        if (until > now + most)
        {
            return null;
        }

        return leases[place] = new Lease(place, player, name, until);
    }

    public void Drop(string place) => leases.Remove(place);

    /// <summary>0: not for sale.</summary>
    public int PriceOf(string player, string item) => prices.GetValueOrDefault(player)?.GetValueOrDefault(item) ?? 0;

    /// <param name="price">0: no longer for sale.</param>
    public void SetPrice(string player, string item, int price)
    {
        if (!prices.TryGetValue(player, out Dictionary<string, int>? own))
        {
            prices[player] = own = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        if (price <= 0)
        {
            own.Remove(item);
        }
        else
        {
            own[item] = price;
        }
    }
}
