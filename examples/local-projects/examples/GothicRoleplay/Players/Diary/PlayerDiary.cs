namespace GothicRoleplay.Players.Diary;

/// <summary>
/// Changes of one character waiting to be saved with it. Repeated ones are joined, so an hour of work is not a thousand
/// lines. Logic only, without the server and the database.
/// </summary>
public sealed class PlayerDiary(DiaryCauses causes)
{
    /// <summary>Without a database nobody takes the entries away.</summary>
    public const int MostWaiting = 2000;

    private readonly List<DiaryEntry> waiting = [];

    /// <summary>False until the saved state is known: restoring it is not a change.</summary>
    public bool IsOpen { get; private set; }

    public void Open() => IsOpen = true;

    /// <param name="own">A cause that is certain, e.g. a blow; otherwise the current one counts.</param>
    public void Note(string kind, string subject, int change, int result, DiaryCause own = default)
    {
        if (!IsOpen)
        {
            return;
        }

        DiaryCause cause = own.Source is { Length: > 0 } ? own : causes.Current;
        var entry = new DiaryEntry(DateTimeOffset.UtcNow, kind, subject, change, result, cause.Source, cause.Detail);
        int same = waiting.FindLastIndex(earlier => IsSame(earlier, entry));
        if (same >= 0)
        {
            waiting[same] = entry with { Change = waiting[same].Change + change };
        }
        else if (waiting.Count < MostWaiting)
        {
            waiting.Add(entry);
        }
    }

    public IReadOnlyList<DiaryEntry> Take()
    {
        DiaryEntry[] taken = [.. waiting];
        waiting.Clear();
        return taken;
    }

    private static bool IsSame(DiaryEntry earlier, DiaryEntry entry) =>
        earlier.Kind == entry.Kind
        && earlier.Subject == entry.Subject
        && earlier.Source == entry.Source
        && earlier.Detail == entry.Detail
        && Math.Sign(earlier.Change) == Math.Sign(entry.Change);
}
