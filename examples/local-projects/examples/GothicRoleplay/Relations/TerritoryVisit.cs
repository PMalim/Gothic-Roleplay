namespace GothicRoleplay.Relations;

/// <summary>
/// Whose land one player is on and what they have been told about it. Only walking in is news: not a login on the spot, not
/// a step over the border and back.
/// </summary>
public sealed class TerritoryVisit
{
    /// <summary>After a login the character may still be on its way to the saved place.</summary>
    public static readonly TimeSpan Settling = TimeSpan.FromSeconds(3);
    /// <summary>Whoever returns sooner has not really left.</summary>
    public static readonly TimeSpan ShortAbsence = TimeSpan.FromMinutes(2);

    private readonly Dictionary<string, (Attitude Attitude, TimeSpan SeenAt)> known = new(StringComparer.OrdinalIgnoreCase);
    private TimeSpan? startedAt;
    private string candidate = "";

    /// <summary>The community whose land it is; empty: nobody's.</summary>
    public string Community { get; private set; } = "";

    /// <summary>Called every moment with the land the player stands on.</summary>
    /// <param name="attitudeOf">How the community treats the player.</param>
    /// <returns>True: the player has just walked in and should be told.</returns>
    public bool Enter(string community, TimeSpan now, Func<string, Attitude> attitudeOf)
    {
        startedAt ??= now;
        bool isSettling = now - startedAt < Settling;
        // Seen twice in a row, so that one wrong position does not count.
        bool isSure = isSettling || community == candidate;
        candidate = community;
        if (!isSure)
        {
            return false;
        }

        bool hasMoved = community != Community;
        Community = community;
        if (community.Length == 0)
        {
            return false;
        }

        if (!hasMoved)
        {
            // Only the time: a changed attitude is news on the next entry.
            known[community] = (known[community].Attitude, now);
            return false;
        }

        Attitude attitude = attitudeOf(community);
        bool isBack = known.TryGetValue(community, out (Attitude Attitude, TimeSpan SeenAt) last)
            && last.Attitude == attitude
            && now - last.SeenAt < ShortAbsence;
        known[community] = (attitude, now);
        return !isSettling && !isBack;
    }
}
