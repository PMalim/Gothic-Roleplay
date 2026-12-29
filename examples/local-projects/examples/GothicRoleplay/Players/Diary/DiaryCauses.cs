namespace GothicRoleplay.Players.Diary;

/// <summary>Why something changed, e.g. "market" and its id.</summary>
public readonly record struct DiaryCause(string Source, string Detail = "")
{
    public static DiaryCause None { get; } = new("");
    public bool IsKnown => Source.Length > 0;
}

/// <summary>
/// The cause of what is happening right now. The code that gives or takes says it once, and everything changed inside gets
/// it. The innermost one counts: a mission finished in a dialogue pays for the mission. Only for the thread of the game.
/// </summary>
public sealed class DiaryCauses
{
    public DiaryCause Current { get; private set; } = DiaryCause.None;

    public Scope Begin(string source, string detail = "") => Begin(new DiaryCause(source, detail));

    public Scope Begin(DiaryCause cause)
    {
        var scope = new Scope(this, Current);
        Current = cause;
        return scope;
    }

    public readonly struct Scope(DiaryCauses causes, DiaryCause previous) : IDisposable
    {
        public void Dispose() => causes.Current = previous;
    }
}
