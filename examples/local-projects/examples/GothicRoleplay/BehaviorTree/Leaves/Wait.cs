using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>Waits a random time from <c>min</c> to <c>max</c> (Running), then Success.</summary>
public sealed class Wait(string? name, TimeSpan min, TimeSpan max) : Node(name)
{
    private TimeSpan until, now;

    protected override void OnEnter(BtContext context) =>
        until = context.Now + min + (max - min) * context.Random.NextDouble();

    protected override NodeStatus Execute(BtContext context)
    {
        now = context.Now;
        return context.Now >= until ? NodeStatus.Success : NodeStatus.Running;
    }

    public override string Describe() => IsRunning
        ? Tr($"{Math.Max(0, (until - now).TotalSeconds).ToString("0", CultureInfo.InvariantCulture)} s left")
        : $"{min.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)}–{max.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s";
}
