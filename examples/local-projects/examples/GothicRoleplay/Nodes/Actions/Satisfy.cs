using System.Globalization;

namespace GothicRoleplay.Nodes;

/// <summary>
/// Satisfies a need while its child runs: <c>need</c> falls by <c>rate</c> per second; with <c>until</c> the child is
/// aborted and the node succeeds (has eaten, has slept).
/// </summary>
public sealed class Satisfy(string need, double rate, double until, Node child) : Decorator(null, child)
{
    private TimeSpan last;

    protected override void OnEnter(BtContext context) => last = context.Now;

    protected override NodeStatus Execute(BtContext context)
    {
        NodeStatus status = Child.Tick(context);
        double dt = (context.Now - last).TotalSeconds;
        last = context.Now;
        string key = "need." + need;
        double value = Math.Max(0, context.Board.Number(key) - rate * dt);
        context.Board.Set(key, Math.Round(value, 3));
        if (status == NodeStatus.Running && value <= until)
        {
            Child.Abort(context);
            return NodeStatus.Success;
        }
        return status;
    }

    public override string Describe() => Tr($"{need} -{rate.ToString("0.###", CultureInfo.InvariantCulture)}/s to {until.ToString("0.##", CultureInfo.InvariantCulture)}");
}
