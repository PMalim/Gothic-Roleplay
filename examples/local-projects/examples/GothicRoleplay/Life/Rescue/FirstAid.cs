using GothicRoleplay.Items;

namespace GothicRoleplay.Life;

/// <summary>Bringing an unconscious player round with a healing item. Logic only, without the server.</summary>
public static class FirstAid
{
    /// <summary>How close (cm) one has to be to help, and how far one may move while helping.</summary>
    public const double Range = 300;
    public const double MostMove = 100;

    /// <summary>Nobody gets up with less than this part of the maximum.</summary>
    public const double LeastHealth = 0.1;

    /// <summary>The instances of food start with it. An unconscious person cannot eat.</summary>
    private const string FoodPrefix = "ITFO";

    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(3);

    /// <summary>Potions, herbs and everything else that always gives health and is not food.</summary>
    public static bool CanTreat(string item, ItemDefinition? definition) =>
        definition is { Reusable: false }
        && !item.StartsWith(FoodPrefix, StringComparison.OrdinalIgnoreCase)
        && HealthEffects(definition).Any()
        && HealthEffects(definition).All(effect => effect.Amount >= 0 && effect.Percent >= 0);

    /// <summary>Health of the player who gets up after this item.</summary>
    public static int HealthAfter(ItemDefinition definition, int maxHealth)
    {
        double healed = HealthEffects(definition).Sum(effect => effect.Amount + maxHealth * effect.Percent / 100);
        return HealthAfter(maxHealth > 0 ? healed / maxHealth : 1, maxHealth);
    }

    /// <summary>Health of the player who gets up healed by this part (0 to 1) of the maximum.</summary>
    public static int HealthAfter(double part, int maxHealth) =>
        (int)Math.Clamp(Math.Round(maxHealth * Math.Max(part, LeastHealth)), 1, Math.Max(1, maxHealth));

    private static IEnumerable<HealthEffect> HealthEffects(ItemDefinition definition) =>
        definition.Effects.OfType<HealthEffect>().Where(effect => effect.Chance is null);
}
