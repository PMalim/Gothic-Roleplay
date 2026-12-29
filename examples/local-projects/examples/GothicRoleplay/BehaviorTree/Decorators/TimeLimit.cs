using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>The child gets at most <c>limit</c> of time; then it is aborted and the node returns Failure.</summary>
public sealed class TimeLimit(string? name, Node child, TimeSpan limit) : Decorator(name, child)
{
    private TimeSpan until;

    protected override void OnEnter(BtContext context) => until = context.Now + limit;

    protected override NodeStatus Execute(BtContext context)
    {
        if (context.Now >= until) { Child.Abort(context); return NodeStatus.Failure; }
        return Child.Tick(context);
    }

    public override string Describe() => $"limit {limit.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s";
}
