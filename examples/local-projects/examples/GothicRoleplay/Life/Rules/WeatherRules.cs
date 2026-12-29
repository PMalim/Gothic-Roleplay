using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.cold: cold nights and rain. 100 is frozen through.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ColdRules
{
    /// <summary>Cold gained in a real minute outside at night, and how many times faster in the rain.</summary>
    public double NightPerMinute { get; init; } = 3;
    public double RainFactor { get; init; } = 2;
    /// <summary>Cold lost in a real minute under a roof, by a fire or in daylight.</summary>
    public double WarmPerMinute { get; init; } = 12;
    /// <summary>A fire this close (cm) warms, and these are fires: beginnings of names of models.</summary>
    public double FireReach { get; init; } = 500;
    public List<string> Fires { get; init; } = ["BARBQ", "STOVE", "CAULDRON", "BSFIRE", "FIREPLACE"];
    public double ChilledAt { get; init; } = 60;
    public double Rest { get; init; } = 0.7;
    /// <summary>The chance (0-1) of a fever for whoever freezes through.</summary>
    public double Fever { get; init; } = 0.4;

    internal void Check() => LifeCheck.Demand(
        NightPerMinute >= 0 && RainFactor >= 0 && WarmPerMinute > 0 && FireReach >= 0 && ChilledAt is > 0 and <= 100 && Rest > 0 && Fever is >= 0 and <= 1,
        Tr("rules.cold: 'warmPerMinute' and 'rest' greater than zero, 'chilledAt' up to 100, 'fever' from 0 to 1, the rest not negative"));
}

/// <summary>life.json, rules.sleep: somebody who has not slept for long rests more slowly.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SleepRules
{
    /// <summary>Tired after so many hours of playing without a bed.</summary>
    public double TiredAfterHours { get; init; } = 3;
    public double Rest { get; init; } = 0.8;

    internal void Check() => LifeCheck.Demand(TiredAfterHours > 0 && Rest > 0, Tr("rules.sleep: 'tiredAfterHours' and 'rest' must be greater than zero"));
}

/// <summary>life.json, rules.weather: rain is drawn anew for every day of the game.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record WeatherRules
{
    /// <summary>The chance (0-1) of rain on a day.</summary>
    public double Chance { get; init; } = 0.35;
    public int ShortestHours { get; init; } = 2;
    public int LongestHours { get; init; } = 5;
    /// <summary>How many times faster fields grow in the rain.</summary>
    public double Growth { get; init; } = 1.6;

    internal void Check() => LifeCheck.Demand(
        Chance is >= 0 and <= 1 && ShortestHours >= 1 && LongestHours >= ShortestHours && LongestHours <= 12 && Growth > 0,
        Tr("rules.weather: 'chance' from 0 to 1, hours from 1 to 12, 'growth' greater than zero"));
}

/// <summary>Hours of rain on one day of the game; null: a dry day.</summary>
public sealed record Rain(int From, int To)
{
    public static Rain? Draw(WeatherRules rules, Random random)
    {
        if (random.NextDouble() >= rules.Chance)
        {
            return null;
        }

        int length = random.Next(rules.ShortestHours, rules.LongestHours + 1);
        int from = random.Next(0, 24 - length);
        return new Rain(from, from + length);
    }

    public bool FallsAt(int minute) => minute >= From * 60 && minute < To * 60;
}
