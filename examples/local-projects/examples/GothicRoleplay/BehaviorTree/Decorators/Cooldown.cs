using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>After its child ends it blocks it for <c>period</c> (returning Failure without starting it).</summary>
public sealed class Cooldown(string? name, Node child, TimeSpan period, bool onlyAfterSuccess) : Decorator(name, child)
{
    private TimeSpan readyAt = TimeSpan.MinValue;
    private TimeSpan lastNow;

    protected override NodeStatus Execute(BtContext context)
    {
        lastNow = context.Now;
        if (context.Now < readyAt) return NodeStatus.Failure;
        NodeStatus status = Child.Tick(context);
        if (status == NodeStatus.Success || (status == NodeStatus.Failure && !onlyAfterSuccess)) readyAt = context.Now + period;
        return status;
    }

    public override string Describe() => lastNow < readyAt
        ? Tr($"ready in {(readyAt - lastNow).TotalSeconds.ToString("0", CultureInfo.InvariantCulture)} s")
        : $"co {period.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s";
}
