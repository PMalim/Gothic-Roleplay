namespace GothicRoleplay.Players;

/// <summary>
/// Stamina of one player: gathering and work use it up, and it returns by itself after a moment of rest and after eating.
/// </summary>
public sealed class Stamina(double value, double maximum)
{
    private double restIn;

    public double Value { get; private set; } = Math.Clamp(value, 0, maximum);
    public double Maximum { get; private set; } = maximum;

    /// <summary>An administrator may have changed the maximum during the game.</summary>
    public void Limit(double maximum)
    {
        Maximum = maximum;
        Value = Math.Min(Value, maximum);
    }

    public bool Has(double amount) => Value + 0.0001 >= Math.Min(amount, Maximum);

    /// <summary>
    /// Returns false and takes nothing when there is too little strength. Work harder than the maximum needs full stamina.
    /// </summary>
    public bool TrySpend(double amount, double restAfterSeconds)
    {
        if (!Has(amount))
        {
            return false;
        }

        Value = Math.Max(0, Value - amount);
        restIn = Math.Max(restIn, amount > 0 ? restAfterSeconds : 0);
        return true;
    }

    public void Change(double amount) => Value = Math.Clamp(Value + amount, 0, Maximum);

    public void Refill() => Value = Maximum;

    public void Rest(double seconds, double perSecond)
    {
        double rested = Math.Max(0, seconds - restIn);
        restIn = Math.Max(0, restIn - seconds);
        Change(rested * perSecond);
    }
}
