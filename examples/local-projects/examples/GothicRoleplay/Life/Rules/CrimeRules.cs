using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.crime: what a community does when somebody of it sees a crime.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CrimeRules
{
    /// <summary>Kinds of communities that give fines ("kind" in settings.json); others settle it themselves.</summary>
    public List<string> Kinds { get; init; } = ["farm", "city", "monastery", "tavern"];
    /// <summary>Fine for a stolen piece.</summary>
    public int Theft { get; init; } = 10;
    /// <summary>Fine for a hit.</summary>
    public int Hit { get; init; } = 15;
    /// <summary>Fine for a killing.</summary>
    public int Kill { get; init; } = 400;
    public int Highest { get; init; } = 1000;
    /// <summary>Somebody awake this close (cm) is a witness.</summary>
    public double WitnessRadius { get; init; } = 1500;
    /// <summary>Whoever is beaten with a fine at least this high wakes up in the cell.</summary>
    public int ArrestAt { get; init; } = 50;
    /// <summary>Time in the cell for a piece of gold, counted only in the game.</summary>
    public double SecondsPerGold { get; init; } = 2;
    public double LongestMinutes { get; init; } = 10;
    public PointDef Cell { get; init; } = new();
    /// <summary>One cannot go further (cm) from the middle of the cell.</summary>
    public double CellRadius { get; init; } = 250;
    /// <summary>Where a prisoner is let out.</summary>
    public PointDef Exit { get; init; } = new();

    public int SentenceFor(int fine) => (int)Math.Clamp(fine * SecondsPerGold, 1, LongestMinutes * 60);

    internal void Check()
    {
        LifeCheck.Demand(Theft >= 0 && Hit >= 0 && Kill >= 0 && Highest >= 1 && ArrestAt >= 1, Tr("rules.crime: fines cannot be negative, 'highest' and 'arrestAt' must be at least 1"));
        LifeCheck.Demand(WitnessRadius > 0 && SecondsPerGold > 0 && LongestMinutes > 0 && CellRadius > 0, Tr("rules.crime: distances and times must be greater than zero"));
    }
}
