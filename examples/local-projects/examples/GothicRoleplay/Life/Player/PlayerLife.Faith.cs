namespace GothicRoleplay.Life;

/// <summary>Faith in one of the gods.</summary>
public sealed partial class PlayerLife
{
    private const string FaithPrefix = Prefix + "faith/";
    private const string PrayersFact = Prefix + "prayers";

    /// <summary>The god the player follows (a key from "gods"); empty: none.</summary>
    public string God => memory.Entries
        .FirstOrDefault(entry => entry.Value > 0 && entry.Fact.StartsWith(FaithPrefix, StringComparison.OrdinalIgnoreCase))?.Fact[FaithPrefix.Length..] ?? "";

    /// <summary>One more is remembered, because a fresh follower has no faith yet and still follows the god.</summary>
    public int Faith => Math.Max(0, memory.Recall(FaithPrefix + God) - 1);

    public bool Follows(string god) => god.Length > 0 && God.Equals(god, StringComparison.OrdinalIgnoreCase);

    /// <summary>The faith in the former god is lost.</summary>
    public void Follow(string god, DateTimeOffset now)
    {
        if (Follows(god))
        {
            return;
        }

        Abandon();
        memory.Remember(FaithPrefix + god, 1, now);
    }

    public void Abandon() => memory.ForgetAll(FaithPrefix);

    /// <summary>How many more prayers strengthen the faith today.</summary>
    public int PrayersLeft(DateTimeOffset now) => Math.Max(0, rules.Faith.PerDay - PrayersOn(now));

    /// <returns>Faith gained; zero when the player has prayed enough today or cannot believe more.</returns>
    public int Pray(DateTimeOffset now)
    {
        if (God is not { Length: > 0 } god || PrayersLeft(now) == 0)
        {
            return 0;
        }

        int before = Faith;
        int after = Math.Min(rules.Faith.Most, before + rules.Faith.Gain);
        memory.Remember(PrayersFact, PrayersOn(now) + 1, now);
        memory.Remember(FaithPrefix + god, after + 1, now);
        return after - before;
    }

    private int PrayersOn(DateTimeOffset now) =>
        memory.ChangedAt(PrayersFact) is { } last && last.ToLocalTime().Date == now.ToLocalTime().Date ? memory.Recall(PrayersFact) : 0;
}
