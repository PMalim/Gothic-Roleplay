namespace GothicRoleplay.Life;

/// <summary>
/// Things two players give each other at the same moment. Every change takes back both consents, so nobody gets something
/// else than what they agreed to.
/// </summary>
public sealed class Exchange(string one, string other)
{
    private readonly Dictionary<string, Dictionary<string, int>> offers = new()
    {
        [one] = new(StringComparer.OrdinalIgnoreCase),
        [other] = new(StringComparer.OrdinalIgnoreCase),
    };

    private readonly HashSet<string> agreed = [];

    /// <summary>Grows with every change of an offer, so a consent is always given to something seen.</summary>
    public int Version { get; private set; }

    public bool Has(string player) => offers.ContainsKey(player);

    public string Partner(string player) => player == one ? other : one;

    public IReadOnlyDictionary<string, int> OfferOf(string player) => offers[player];

    public bool HasAgreed(string player) => agreed.Contains(player);

    public bool IsEmpty => offers.Values.All(offer => offer.Count == 0);

    /// <param name="amount">How many are offered from now on.</param>
    /// <param name="owned">How many the player has at all; more cannot be offered.</param>
    public void Set(string player, string item, int amount, int owned)
    {
        int wanted = Math.Clamp(amount, 0, Math.Max(0, owned));
        if (wanted == offers[player].GetValueOrDefault(item))
        {
            return;
        }

        if (wanted == 0)
        {
            offers[player].Remove(item);
        }
        else
        {
            offers[player][item] = wanted;
        }

        Version++;
        agreed.Clear();
    }

    /// <returns>True: both agree now.</returns>
    public bool Agree(string player)
    {
        agreed.Add(player);
        return agreed.Count == 2 && !IsEmpty;
    }

    public void TakeBack(string player) => agreed.Remove(player);

    public void Disagree() => agreed.Clear();
}
