namespace GothicRoleplay.Life;

/// <summary>Who fights whom in a tournament: the loser is out, the winner waits for the next round.</summary>
public sealed class Bracket(IEnumerable<string> entrants)
{
    private readonly List<string> waiting = [.. entrants];
    private readonly List<string> won = [];
    private readonly List<string> beaten = [];

    public (string One, string Other)? Pair { get; private set; }

    /// <summary>The winner once nobody else is left.</summary>
    public string? Champion => Pair is null && waiting.Count + won.Count == 1 ? waiting.Concat(won).First() : null;

    /// <summary>From the best: the champion, then those beaten last.</summary>
    public IReadOnlyList<string> Places => [.. Champion is { } champion ? [champion] : Array.Empty<string>(), .. Enumerable.Reverse(beaten)];

    /// <summary>The next two; null: the tournament is over.</summary>
    public (string One, string Other)? Next()
    {
        if (Pair is not null)
        {
            return Pair;
        }

        if (waiting.Count == 1 && won.Count > 0)
        {
            // An odd one goes on without a fight.
            won.Insert(0, waiting[0]);
            waiting.Clear();
        }

        if (waiting.Count == 0)
        {
            waiting.AddRange(won);
            won.Clear();
        }

        if (waiting.Count < 2)
        {
            return null;
        }

        Pair = (waiting[0], waiting[1]);
        waiting.RemoveRange(0, 2);
        return Pair;
    }

    public void Lose(string loser)
    {
        if (Pair is { } pair && (pair.One == loser || pair.Other == loser))
        {
            won.Add(pair.One == loser ? pair.Other : pair.One);
            beaten.Add(loser);
            Pair = null;
            return;
        }

        if (waiting.Remove(loser) || won.Remove(loser))
        {
            beaten.Add(loser);
        }
    }
}
