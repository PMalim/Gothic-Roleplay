namespace GothicRoleplay.Prologue;

/// <summary>What a character is better or worse at because of where they come from. The ones and the zero change nothing.</summary>
public sealed class OriginPerks
{
    public static readonly OriginPerks None = new();

    /// <summary>Points added to the largest stamina.</summary>
    public double Stamina { get; init; }
    /// <summary>Multiplier of the stamina a gathered piece costs.</summary>
    public double GatherCost { get; init; } = 1;
    /// <summary>Multiplier of the stamina work at a station costs.</summary>
    public double WorkCost { get; init; } = 1;
    /// <summary>Multiplier of what markets want.</summary>
    public double BuyPrice { get; init; } = 1;
    /// <summary>Multiplier of what markets pay.</summary>
    public double SellPrice { get; init; } = 1;

    public bool IsCorrect =>
        Math.Abs(Stamina) <= 1000 && new[] { GatherCost, WorkCost, BuyPrice, SellPrice }.All(factor => factor is >= 0 and <= 10);

    public IEnumerable<string> Lines()
    {
        if (Stamina != 0)
        {
            yield return Tr($"Stamina: {Signed(Stamina)}");
        }

        if (GatherCost != 1)
        {
            yield return Tr($"Tiredness from gathering: {Percent(GatherCost)}");
        }

        if (WorkCost != 1)
        {
            yield return Tr($"Tiredness from crafting: {Percent(WorkCost)}");
        }

        if (BuyPrice != 1)
        {
            yield return Tr($"Prices when buying: {Percent(BuyPrice)}");
        }

        if (SellPrice != 1)
        {
            yield return Tr($"Prices when selling: {Percent(SellPrice)}");
        }
    }

    private static string Percent(double factor) => Signed(Math.Round((factor - 1) * 100)) + "%";

    private static string Signed(double value) => value > 0 ? $"+{value}" : $"{value}";
}
