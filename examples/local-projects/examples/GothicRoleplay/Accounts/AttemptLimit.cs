namespace GothicRoleplay.Accounts;

/// <summary>How many tries there are before one has to wait. Used only on the game thread.</summary>
public sealed class AttemptLimit(int most, TimeSpan period)
{
    private readonly Dictionary<string, (int Count, TimeSpan Until)> attempts = new(StringComparer.OrdinalIgnoreCase);

    public TimeSpan WaitFor(string who, TimeSpan now) =>
        attempts.TryGetValue(who, out (int Count, TimeSpan Until) made) && made.Count >= most && made.Until > now ? made.Until - now : TimeSpan.Zero;

    public void Add(string who, TimeSpan now)
    {
        foreach (string old in attempts.Where(entry => entry.Value.Until <= now).Select(entry => entry.Key).ToArray())
        {
            attempts.Remove(old);
        }

        attempts[who] = (attempts.GetValueOrDefault(who).Count + 1, now + period);
    }

    public void Clear(string who) => attempts.Remove(who);
}
