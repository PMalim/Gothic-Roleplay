namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// Conditional aborts as in Unity:
/// <list type="bullet">
/// <item><b>None</b>: the running child goes on, earlier ones are not checked again.</item>
/// <item><b>Self</b> (Sequence): the conditions before the running step are checked every tick; when one stops being met,
/// the sequence aborts the step and returns Failure.</item>
/// <item><b>LowerPriority</b> (Selector): branches of higher priority are checked every tick; when one starts, it aborts the
/// running branch of lower priority.</item>
/// <item><b>Both</b>: both at once.</item>
/// </list>
/// </summary>
public enum AbortType { None, Self, LowerPriority, Both }

public abstract class Composite : Node
{
    private readonly Node[] children;

    protected Composite(string? name, IEnumerable<Node> children, AbortType abort = AbortType.None) : base(name)
    {
        this.children = [.. children.Select(Adopt)];
        Aborts = abort;
    }

    public override IReadOnlyList<Node> Children => children;
    public AbortType Aborts { get; }
    protected bool AbortsSelf => Aborts is AbortType.Self or AbortType.Both;
    protected bool AbortsLower => Aborts is AbortType.LowerPriority or AbortType.Both;

    /// <summary>Index of the running child (or of the next one to start).</summary>
    protected int Current { get; set; }

    protected override void OnEnter(BtContext context) => Current = 0;
    protected override void OnAbort(BtContext context) => Current = 0;

    public override string Describe() => Aborts == AbortType.None ? "" : "abort: " + Aborts;

    /// <summary>Aborts all running children except the given one (e.g. after a change of branch).</summary>
    protected void AbortOthers(BtContext context, int keep = -1)
    {
        for (int i = 0; i < children.Length; i++) if (i != keep) children[i].Abort(context);
    }
}
