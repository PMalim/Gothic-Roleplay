using GothicRoleplay.Players;

namespace GothicRoleplay.Life;

/// <summary>
/// Everyday life of one player: experience, fines, pay, hunger, a room and a horse. Everything is kept in the memory of the
/// player, which is saved with the character. Logic only, without the server.
/// </summary>
public sealed partial class PlayerLife(PlayerMemory memory, LifeRules rules)
{
    /// <summary>The beginning of facts that belong to everyday life.</summary>
    public const string Prefix = "life:";
    private const string ExperienceFact = Prefix + "experience";
    private const string PointsFact = Prefix + "points";
    private const string FoodFact = Prefix + "food";
    private const string JailFact = Prefix + "jail";

    public int Experience => memory.Recall(ExperienceFact);
    public int Points => memory.Recall(PointsFact);
    public int Level => rules.Levels.LevelAt(Experience);

    /// <returns>How many levels the player has gained.</returns>
    public int Earn(int experience, DateTimeOffset now)
    {
        int before = Level;
        int most = rules.Levels.ExperienceFor(rules.Levels.Highest);
        memory.Remember(ExperienceFact, (int)Math.Clamp((long)Experience + experience, 0, most), now);
        int gained = Level - before;
        if (gained > 0)
        {
            ChangePoints(gained * rules.Levels.Points, now);
        }

        return gained;
    }

    public void ChangePoints(int amount, DateTimeOffset now) => memory.Remember(PointsFact, Math.Max(0, Points + amount), now);

    /// <summary>Gold waiting for work already done.</summary>
    public int WageIn(string community) => memory.Recall(WageFact(community));

    /// <summary>Work pays off a fine first.</summary>
    /// <returns>True: the last of the fine has just been worked off.</returns>
    public bool AddWage(string community, int gold, DateTimeOffset now)
    {
        int fine = FineIn(community);
        int repaid = Math.Min(fine, gold);
        if (repaid > 0)
        {
            SetFine(community, fine - repaid, now);
        }

        if (gold > repaid)
        {
            memory.Remember(WageFact(community), WageIn(community) + gold - repaid, now);
        }

        return fine > 0 && fine == repaid;
    }

    public void SetWage(string community, int gold, DateTimeOffset now)
    {
        if (gold <= 0)
        {
            memory.Forget(WageFact(community));
        }
        else
        {
            memory.Remember(WageFact(community), gold, now);
        }
    }

    public int TakeWage(string community)
    {
        int wage = WageIn(community);
        memory.Forget(WageFact(community));
        return wage;
    }

    public int FineIn(string community) => memory.Recall(FineFact(community));

    public IReadOnlyDictionary<string, int> Fines => InCommunities(FineFact(""));

    public IReadOnlyDictionary<string, int> Wages => InCommunities(WageFact(""));

    private Dictionary<string, int> InCommunities(string prefix) => memory.Entries
        .Where(entry => entry.Value > 0 && entry.Fact.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        .ToDictionary(entry => entry.Fact[prefix.Length..], entry => entry.Value, StringComparer.OrdinalIgnoreCase);

    public void AddFine(string community, int gold, DateTimeOffset now) => SetFine(community, FineIn(community) + gold, now);

    public void SetFine(string community, int gold, DateTimeOffset now)
    {
        if (gold <= 0)
        {
            memory.Forget(FineFact(community));
        }
        else
        {
            memory.Remember(FineFact(community), Math.Min(gold, rules.Crime.Highest), now);
        }
    }

    /// <summary>Seconds of playing left in the cell.</summary>
    public int Sentence => memory.Recall(JailFact);

    /// <summary>All fines turn into time in the cell.</summary>
    public int Imprison(DateTimeOffset now)
    {
        int seconds = rules.Crime.SentenceFor(Fines.Values.Sum());
        memory.ForgetAll(FineFact(""));
        memory.Remember(JailFact, seconds, now);
        return seconds;
    }

    /// <returns>True: the sentence has just ended.</returns>
    public bool Serve(int seconds, DateTimeOffset now)
    {
        int left = Sentence;
        if (left == 0)
        {
            return false;
        }

        if (left > seconds)
        {
            memory.Remember(JailFact, left - seconds, now);
            return false;
        }

        memory.Forget(JailFact);
        return true;
    }

    /// <summary>The next second opens the cell, so the player leaves it in the usual way.</summary>
    public void Release(DateTimeOffset now)
    {
        if (Sentence > 0)
        {
            memory.Remember(JailFact, 1, now);
        }
    }

    private static string WageFact(string community) => $"{Prefix}wage/{community}";

    private static string FineFact(string community) => $"{Prefix}fine/{community}";
}
