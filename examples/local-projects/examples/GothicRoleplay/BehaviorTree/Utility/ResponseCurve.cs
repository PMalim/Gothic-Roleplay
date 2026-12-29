using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

public enum CurveKind { Linear, Quadratic, Inverse, Logistic, Step }

/// <summary>
/// A response curve (utility AI): turns an input 0..1 into a score 0..1. Linear: <c>slope·x + offset</c>; Quadratic:
/// <c>x^exponent</c>; Inverse: <c>1 − x</c>; Logistic: a soft threshold at <c>threshold</c> with the steepness <c>slope</c>;
/// Step: 0 below <c>threshold</c>, 1 from it on.
/// </summary>
public sealed record ResponseCurve(CurveKind Kind, double Slope = 1, double Exponent = 2, double Offset = 0, double Threshold = 0.5)
{
    public static readonly ResponseCurve Identity = new(CurveKind.Linear);

    public double Evaluate(double x)
    {
        x = Math.Clamp(x, 0, 1);
        double y = Kind switch
        {
            CurveKind.Linear => Slope * x + Offset,
            CurveKind.Quadratic => Math.Pow(x, Exponent) + Offset,
            CurveKind.Inverse => 1 - x + Offset,
            CurveKind.Logistic => 1 / (1 + Math.Exp(-Slope * 10 * (x - Threshold))) + Offset,
            CurveKind.Step => (x >= Threshold ? 1 : 0) + Offset,
            _ => x,
        };
        return Math.Clamp(y, 0, 1);
    }

    public override string ToString() => Kind switch
    {
        CurveKind.Linear when Slope == 1 && Offset == 0 => "x",
        CurveKind.Quadratic => "x^" + Exponent.ToString("0.#", CultureInfo.InvariantCulture),
        CurveKind.Logistic or CurveKind.Step => Kind.ToString().ToLowerInvariant() + "@" + Threshold.ToString("0.##", CultureInfo.InvariantCulture),
        _ => Kind.ToString().ToLowerInvariant(),
    };
}
