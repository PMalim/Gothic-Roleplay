namespace GothicRoleplay.Agents;

/// <summary>
/// Which NPC helps which unconscious player. One at a time, the nearest first, and whoever failed lets others try. Logic
/// only, without the server.
/// </summary>
public sealed class Rescues
{
    /// <summary>A helper who has not finished by then is no longer waited for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);
    /// <summary>Whoever could not get there tries again after this time.</summary>
    private static readonly TimeSpan RestAfterFailure = TimeSpan.FromSeconds(60);
    /// <summary>In this time the news spreads from the nearest characters to the whole radius.</summary>
    private static readonly TimeSpan NewsSpreads = TimeSpan.FromSeconds(4);

    private sealed class Fall(TimeSpan at)
    {
        public TimeSpan At { get; } = at;
        public string Helper { get; set; } = "";
        public TimeSpan HelpedSince { get; set; }
        public Dictionary<string, TimeSpan> Failed { get; } = [];
    }

    private readonly Dictionary<string, Fall> falls = new(StringComparer.OrdinalIgnoreCase);

    public bool IsAnybodyDown => falls.Count > 0;

    public bool IsDown(string player) => falls.ContainsKey(player);

    /// <summary>Who lies unconscious now. Whoever got up is forgotten.</summary>
    public void Update(IReadOnlyCollection<string> down, TimeSpan now)
    {
        foreach (string risen in falls.Keys.Where(player => !down.Contains(player, StringComparer.OrdinalIgnoreCase)).ToArray())
        {
            falls.Remove(risen);
        }

        foreach (string player in down)
        {
            falls.TryAdd(player, new Fall(now));
        }
    }

    /// <param name="distance">From the character to the player (cm).</param>
    public bool MayHelp(string npc, string player, double distance, TimeSpan now, RescueRules rules)
    {
        if (!falls.TryGetValue(player, out Fall? fall) || distance > ReachedBy(now - fall.At, rules))
        {
            return false;
        }

        bool isTaken = fall.Helper.Length > 0 && fall.Helper != npc && now - fall.HelpedSince < Patience;
        bool hasJustFailed = fall.Failed.TryGetValue(npc, out TimeSpan failed) && now - failed < RestAfterFailure;
        return !isTaken && !hasJustFailed;
    }

    public void Begin(string npc, string player, TimeSpan now)
    {
        if (falls.TryGetValue(player, out Fall? fall))
        {
            fall.Helper = npc;
            fall.HelpedSince = now;
        }
    }

    public void GiveUp(string npc, string player, TimeSpan now)
    {
        if (!falls.TryGetValue(player, out Fall? fall))
        {
            return;
        }

        fall.Failed[npc] = now;
        if (fall.Helper == npc)
        {
            fall.Helper = "";
        }
    }

    /// <summary>How far (cm) from the player characters already know. Less than zero: nobody yet, players come first.</summary>
    private static double ReachedBy(TimeSpan sinceFall, RescueRules rules)
    {
        TimeSpan spreading = sinceFall - TimeSpan.FromSeconds(rules.AfterSeconds);
        return spreading < TimeSpan.Zero ? -1 : rules.Radius * Math.Min(1, spreading / NewsSpreads);
    }
}
