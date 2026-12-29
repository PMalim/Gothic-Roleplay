namespace GothicRoleplay.Players;

/// <summary>A remembered fact or counter and when it last changed.</summary>
public sealed record MemoryEntry(string Fact, int Value, DateTimeOffset ChangedAt);

/// <summary>
/// What the world remembers about one player: facts from conversations, counters and the progress of missions. Logic only,
/// without the server and the database.
/// </summary>
public sealed class PlayerMemory
{
    private readonly Dictionary<string, MemoryEntry> entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A fact, its value before and after.</summary>
    public event Action<string, int, int>? Changed;

    public IReadOnlyCollection<MemoryEntry> Entries => entries.Values;

    public int Recall(string fact) => entries.GetValueOrDefault(fact)?.Value ?? 0;

    public DateTimeOffset? ChangedAt(string fact) => entries.GetValueOrDefault(fact)?.ChangedAt;

    /// <summary>A zero is remembered too: it counts for "cooldown".</summary>
    public void Remember(string fact, int value, DateTimeOffset now)
    {
        int before = Recall(fact);
        entries[fact] = new MemoryEntry(fact, value, now);
        Tell(fact, before, value);
    }

    public bool Forget(string fact)
    {
        if (!entries.Remove(fact, out MemoryEntry? entry))
        {
            return false;
        }

        Tell(fact, entry.Value, 0);
        return true;
    }

    public void ForgetAll(string prefix)
    {
        foreach (string fact in entries.Keys.Where(fact => fact.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            Forget(fact);
        }
    }

    private void Tell(string fact, int before, int after)
    {
        if (before != after)
        {
            Changed?.Invoke(fact, before, after);
        }
    }

    /// <summary>The state from the database does not replace what the player managed to do before it was loaded.</summary>
    public void Restore(IEnumerable<MemoryEntry> saved)
    {
        foreach (MemoryEntry entry in saved)
        {
            entries.TryAdd(entry.Fact, entry);
        }
    }
}
