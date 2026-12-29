using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>Enters the child with the probability <c>chance</c> (drawn on entry); otherwise Failure.</summary>
public sealed class Probability(string? name, Node child, double chance) : Decorator(name, child)
{
    private bool allowed;

    protected override void OnEnter(BtContext context) => allowed = context.Random.NextDouble() < chance;
    protected override NodeStatus Execute(BtContext context) => allowed ? Child.Tick(context) : NodeStatus.Failure;
    public override string Describe() => Tr($"chance {chance.ToString("0.##", CultureInfo.InvariantCulture)}");
}
