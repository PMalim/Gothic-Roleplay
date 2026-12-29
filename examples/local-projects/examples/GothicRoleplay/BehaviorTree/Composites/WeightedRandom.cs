namespace GothicRoleplay.BehaviorTree;

/// <summary>Draws one child by weight on entry and returns its result.</summary>
public sealed class WeightedRandom : Composite
{
    private readonly double[] weights;
    private int chosen = -1;

    public WeightedRandom(string? name, IEnumerable<Node> children, IReadOnlyList<double>? weights) : base(name, children)
    {
        this.weights = weights is null ? [.. Enumerable.Repeat(1.0, Children.Count)] : [.. weights];
        if (this.weights.Length != Children.Count) throw new ArgumentException(Tr("The number of weights must match the number of children."));
    }

    protected override void OnEnter(BtContext context)
    {
        double total = weights.Sum(), roll = context.Random.NextDouble() * total;
        chosen = Children.Count - 1;
        for (int i = 0; i < weights.Length; i++)
        {
            if (roll < weights[i]) { chosen = i; break; }
            roll -= weights[i];
        }
    }

    protected override NodeStatus Execute(BtContext context) => chosen < 0 ? NodeStatus.Failure : Children[chosen].Tick(context);

    public override string Describe() => Tr("weights: ") + string.Join(", ", weights);
}
