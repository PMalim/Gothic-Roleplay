using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// A utility selector (as in The Sims): picks the option with the highest score and runs it. Scores again every
/// <c>interval</c> and switches when another is better by more than <c>margin</c> (hysteresis: the agent does not flutter
/// between two almost equal activities). After an option ends it picks anew.
/// </summary>
public sealed class UtilitySelector : Composite
{
    private readonly TimeSpan interval;
    private readonly double margin;
    private UtilityOption? current;
    private TimeSpan nextReview;

    public UtilitySelector(string? name, IEnumerable<Node> children, TimeSpan interval, double margin) : base(name, children)
    {
        if (Children.Any(child => child is not UtilityOption)) throw new ArgumentException(Tr("Children of UtilitySelector can only be options (Option)."));
        this.interval = interval;
        this.margin = margin;
    }

    public UtilityOption? CurrentOption => current;

    protected override void OnEnter(BtContext context) => current = null;
    protected override void OnAbort(BtContext context) => current = null;

    protected override NodeStatus Execute(BtContext context)
    {
        if (current is null || context.Now >= nextReview)
        {
            nextReview = context.Now + interval;
            (UtilityOption? best, double bestScore) = Best(context);
            if (best is null)
            {
                current?.Abort(context);
                current = null;
                return NodeStatus.Failure;
            }
            if (current is null) current = best;
            else if (best != current && bestScore > current.LastScore + margin)
            {
                current.Abort(context);
                current = best;
            }
        }
        NodeStatus status = current.Tick(context);
        if (status != NodeStatus.Running) current = null;
        return status;
    }

    private (UtilityOption?, double) Best(BtContext context)
    {
        UtilityOption? best = null;
        double bestScore = 0;
        foreach (UtilityOption option in Children.Cast<UtilityOption>())
        {
            double score = option.Score(context);
            if (score > bestScore) { best = option; bestScore = score; }
        }
        return (best, bestScore);
    }

    public override string Describe() =>
        $"co {interval.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)} s, histereza {margin.ToString("0.##", CultureInfo.InvariantCulture)}"
        + (current is null ? "" : Tr(", chosen: ") + current.Name);
}
