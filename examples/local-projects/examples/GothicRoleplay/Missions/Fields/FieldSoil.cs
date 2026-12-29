namespace GothicRoleplay.Missions;

/// <summary>State of the soil of one field, from 0 to 100. Logic only, without the server.</summary>
public sealed class FieldSoil(double value = FieldSoil.Ordinary)
{
    public const double Best = 100;
    public const double Ordinary = 50;
    /// <summary>The soil wears all the time, so whole points decide that there is nothing left to improve.</summary>
    private const double AsGoodAsBest = 99.5;

    public double Value { get; private set; } = Math.Clamp(value, 0, Best);
    public bool IsBest => Value >= AsGoodAsBest;

    /// <summary>How many times faster things grow now.</summary>
    public double GrowthIn(FieldWork work) => Value < Ordinary
        ? work.WorstGrowth + (1 - work.WorstGrowth) * Value / Ordinary
        : 1 + (work.BestGrowth - 1) * (Value - Ordinary) / (Best - Ordinary);

    public void Improve(FieldWork work) => Change(work.Gain);

    public void Gathered(FieldWork work) => Change(-work.WearPerPiece);

    /// <param name="isTended">An NPC works on the field: it repairs poor soil at the pace at which good soil wears.</param>
    public void Age(FieldWork work, TimeSpan passed, bool isTended)
    {
        double change = work.WearPerHour * passed.TotalHours;
        if (!isTended)
        {
            Change(-change);
        }
        else if (Value > work.WorkersKeep)
        {
            Change(-Math.Min(change, Value - work.WorkersKeep));
        }
        else
        {
            Change(Math.Min(change, work.WorkersKeep - Value));
        }
    }

    private void Change(double points) => Value = Math.Clamp(Value + points, 0, Best);
}
