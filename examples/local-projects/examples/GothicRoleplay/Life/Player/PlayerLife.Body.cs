namespace GothicRoleplay.Life;

/// <summary>Hunger, ailments, cold and sleep.</summary>
public sealed partial class PlayerLife
{
    public const string Wound = "wound";
    public const string Fever = "fever";

    /// <summary>Kept in small parts, because a second of playing changes very little.</summary>
    private const int Precision = 10_000;
    private const double MostCold = 100;
    /// <summary>In seconds; nobody counts further.</summary>
    private const double MostAwake = 360_000;
    private const string ColdFact = Prefix + "cold";
    private const string AwakeFact = Prefix + "awake";

    public double Food => memory.ChangedAt(FoodFact) is null ? rules.Hunger.Start : memory.Recall(FoodFact) / (double)Precision;

    public bool IsWellFed => Food >= rules.Hunger.Full;
    public bool IsHungry => Food < rules.Hunger.Hungry;

    /// <returns>How much fuller the player is.</returns>
    public void Eat(int amount, DateTimeOffset now) => SetFood(Food + amount, now);

    /// <summary>Minutes of playing left until it heals by itself; 0: healthy.</summary>
    public int MinutesOf(string ailment) => (memory.Recall(AilmentFact(ailment)) + 59) / 60;

    public bool IsIll => MinutesOf(Wound) > 0 || MinutesOf(Fever) > 0;

    /// <returns>False: the player already had it.</returns>
    public bool FallIll(string ailment, DateTimeOffset now)
    {
        bool isNew = MinutesOf(ailment) == 0;
        int minutes = ailment == Wound ? rules.Ailments.WoundMinutes : rules.Ailments.FeverMinutes;
        memory.Remember(AilmentFact(ailment), minutes * 60, now);
        return isNew;
    }

    public void Cure() => memory.ForgetAll(AilmentFact(""));

    /// <summary>How many times faster stamina returns.</summary>
    public double Rest => rules.Hunger.RestAt(Food)
        * (IsIll ? rules.Ailments.Rest : 1)
        * (IsChilled ? rules.Cold.Rest : 1)
        * (IsTired ? rules.Sleep.Rest : 1);

    /// <summary>From 0 to 100, frozen through.</summary>
    public double Cold => memory.Recall(ColdFact) / (double)Precision;

    public bool IsChilled => Cold >= rules.Cold.ChilledAt;

    /// <returns>True: the player has just frozen through.</returns>
    public bool Chill(double change, DateTimeOffset now)
    {
        double before = Cold;
        double after = Math.Clamp(before + change, 0, MostCold);
        if (after == before)
        {
            return false;
        }

        if (after == 0)
        {
            memory.Forget(ColdFact);
        }
        else
        {
            memory.Remember(ColdFact, (int)Math.Round(after * Precision), now);
        }

        return after == MostCold;
    }

    /// <summary>Hours of playing since the last sleep.</summary>
    public double AwakeHours => memory.Recall(AwakeFact) / 3600.0;

    public bool IsTired => AwakeHours >= rules.Sleep.TiredAfterHours;

    public void Sleep() => memory.Forget(AwakeFact);

    /// <summary>Time spent in the game makes hungry and heals.</summary>
    public void Live(double seconds, DateTimeOffset now)
    {
        SetFood(Food - rules.Hunger.PerHour * seconds / 3600, now);
        memory.Remember(AwakeFact, (int)Math.Min(memory.Recall(AwakeFact) + Math.Round(seconds), MostAwake), now);
        foreach (string ailment in new[] { Wound, Fever })
        {
            int left = memory.Recall(AilmentFact(ailment));
            if (left > seconds)
            {
                memory.Remember(AilmentFact(ailment), left - (int)seconds, now);
            }
            else if (left > 0)
            {
                memory.Forget(AilmentFact(ailment));
            }
        }
    }

    private void SetFood(double food, DateTimeOffset now) =>
        memory.Remember(FoodFact, (int)Math.Round(Math.Clamp(food, 0, HungerRules.Most) * Precision), now);

    private static string AilmentFact(string ailment) => $"{Prefix}ailment/{ailment}";
}
