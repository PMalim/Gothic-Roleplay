namespace GothicRoleplay.Life;

/// <summary>Which animal follows whom and which one has eaten. Logic only, without the server.</summary>
public sealed class Herd<TBeast, TPlayer>
    where TBeast : class
    where TPlayer : struct
{
    private readonly Dictionary<TBeast, TPlayer> leaders = [];
    private readonly Dictionary<TBeast, TimeSpan> fedAt = [];

    public IReadOnlyCollection<(TBeast Beast, TPlayer Leader)> Led => [.. leaders.Select(pair => (pair.Key, pair.Value))];

    public TPlayer? LeaderOf(TBeast beast) => leaders.TryGetValue(beast, out TPlayer leader) ? leader : null;

    public TBeast? LedBy(TPlayer player) => leaders.FirstOrDefault(pair => pair.Value.Equals(player)).Key;

    /// <summary>One animal follows one player, and one player leads one animal.</summary>
    /// <returns>False: it already follows somebody, or the player already leads another one.</returns>
    public bool TryLead(TBeast beast, TPlayer player) => LedBy(player) is null && leaders.TryAdd(beast, player);

    public bool Release(TBeast beast) => leaders.Remove(beast);

    public bool IsHungry(TBeast beast, TimeSpan now, TimeSpan period) => !fedAt.TryGetValue(beast, out TimeSpan fed) || now - fed >= period;

    public void Feed(TBeast beast, TimeSpan now) => fedAt[beast] = now;

    /// <summary>It is dead or gone from the world.</summary>
    public void Forget(TBeast beast)
    {
        leaders.Remove(beast);
        fedAt.Remove(beast);
    }
}
