using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.hunger: food only changes how fast stamina returns. Nobody dies of hunger.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HungerRules
{
    public const int Most = 100;

    /// <summary>A new character starts with this much (0-100).</summary>
    public int Start { get; init; } = 70;
    /// <summary>Lost in a real hour of playing.</summary>
    public double PerHour { get; init; } = 25;
    /// <summary>From this much on the player is well fed.</summary>
    public int Full { get; init; } = 60;
    /// <summary>Below this the player is hungry.</summary>
    public int Hungry { get; init; } = 20;
    /// <summary>How many times faster stamina returns to the well fed and to the hungry.</summary>
    public double FullRest { get; init; } = 1.3;
    public double HungryRest { get; init; } = 0.7;
    /// <summary>What a piece gives; other food (names from ITFO) gives <see cref="Other"/>.</summary>
    public Dictionary<string, int> Food { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public int Other { get; init; } = 10;

    public int ValueOf(string item)
    {
        foreach ((string food, int value) in Food)
        {
            if (food.Equals(item, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return item.StartsWith("ITFO", StringComparison.OrdinalIgnoreCase) ? Other : 0;
    }

    public double RestAt(double food) => food >= Full ? FullRest : food < Hungry ? HungryRest : 1;

    internal void Check()
    {
        LifeCheck.Demand(Start is >= 0 and <= Most && PerHour >= 0, Tr("rules.hunger: 'start' from 0 to 100, 'perHour' not negative"));
        LifeCheck.Demand(Hungry >= 0 && Hungry <= Full && Full <= Most, Tr("rules.hunger: 'hungry' cannot be more than 'full', and 'full' more than 100"));
        LifeCheck.Demand(FullRest > 0 && HungryRest > 0, Tr("rules.hunger: 'fullRest' and 'hungryRest' must be greater than zero"));
    }
}
