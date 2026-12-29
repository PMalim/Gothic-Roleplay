namespace GothicRoleplay.Agents;

/// <summary>
/// Who met whom lately. Thanks to it a friend greets once in a while and a crowd does not greet all at once. Logic only,
/// without the server.
/// </summary>
public sealed class Greetings
{
    private readonly Dictionary<(string Npc, string Player), TimeSpan> metAt = [];
    private readonly Dictionary<string, TimeSpan> welcomedAt = new(StringComparer.OrdinalIgnoreCase);

    public bool MayGreet(string npc, string player, TimeSpan now, GreetingRules rules) =>
        !IsWithin(metAt, KeyOf(npc, player), now, TimeSpan.FromMinutes(rules.Minutes))
        && !IsWithin(welcomedAt, player, now, TimeSpan.FromSeconds(rules.PauseSeconds));

    public void Greeted(string npc, string player, TimeSpan now)
    {
        Met(npc, player, now);
        welcomedAt[player] = now;
    }

    /// <summary>They have talked, so a greeting right after would be odd.</summary>
    public void Met(string npc, string player, TimeSpan now) => metAt[KeyOf(npc, player)] = now;

    private static bool IsWithin<TKey>(Dictionary<TKey, TimeSpan> times, TKey key, TimeSpan now, TimeSpan period) where TKey : notnull =>
        times.TryGetValue(key, out TimeSpan last) && now - last < period;

    private static (string, string) KeyOf(string npc, string player) => (npc, player.ToLowerInvariant());
}
