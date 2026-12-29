namespace GothicRoleplay.Panel.World;

/// <summary>An entry of the panel's journal: the chat or an act of an administrator.</summary>
internal sealed record LogEntry(long Id, DateTimeOffset At, string Kind, string Who, string Text);

/// <summary>The last entries, in memory; the full history is in the server log.</summary>
internal sealed class RecentLog(int capacity = 1000)
{
    private readonly Queue<LogEntry> entries = new();
    private long lastId;

    public void Add(string kind, string who, string text)
    {
        lock (entries)
        {
            entries.Enqueue(new LogEntry(++lastId, DateTimeOffset.Now, kind, who, text));
            if (entries.Count > capacity)
            {
                entries.Dequeue();
            }
        }
    }

    public IReadOnlyList<LogEntry> After(long id)
    {
        lock (entries)
        {
            return [.. entries.Where(entry => entry.Id > id)];
        }
    }
}
