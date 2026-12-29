using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

/// <summary>One factor of an option's score: a source (e.g. "need:hunger") put through a curve.</summary>
public sealed record Consideration(string Source, Func<BtContext, double> Input, ResponseCurve Curve)
{
    public double Evaluate(BtContext context) => Curve.Evaluate(Input(context));
    public override string ToString() => Curve == ResponseCurve.Identity ? Source : $"{Curve}({Source})";
}

/// <summary>An option of the utility selector: a child scored <c>weight · Π factors</c>. A score of 0 rules it out.</summary>
public sealed class UtilityOption(string? name, Node child, double weight, IReadOnlyList<Consideration> considerations) : Decorator(name, child)
{
    public double Weight { get; } = weight;
    public IReadOnlyList<Consideration> Considerations { get; } = considerations;
    public double LastScore { get; private set; }

    public double Score(BtContext context)
    {
        double score = Weight;
        foreach (Consideration consideration in Considerations)
        {
            score *= consideration.Evaluate(context);
            if (score <= 0) break;
        }
        return LastScore = score;
    }

    protected override NodeStatus Execute(BtContext context) => Child.Tick(context);

    public override string Describe() =>
        Tr($"score {LastScore.ToString("0.00", CultureInfo.InvariantCulture)} = {Weight.ToString("0.##", CultureInfo.InvariantCulture)}")
        + string.Concat(Considerations.Select(c => " · " + c));
}
