using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.faith: what a prayer costs and how fast faith grows.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record FaithRules
{
    /// <summary>The strongest faith.</summary>
    public int Most { get; init; } = 100;
    /// <summary>Stamina taken by one prayer.</summary>
    public double Stamina { get; init; } = 25;
    /// <summary>Time of one prayer.</summary>
    public double Seconds { get; init; } = 10;
    /// <summary>Faith gained by one prayer.</summary>
    public int Gain { get; init; } = 4;
    /// <summary>So many prayers a day strengthen the faith. The next ones only bring the blessing.</summary>
    public int PerDay { get; init; } = 5;

    internal void Check()
    {
        LifeCheck.Demand(Most is >= 1 and <= 10_000 && Gain >= 1 && PerDay >= 1, Tr("rules.faith: 'most' from 1 to 10000, 'gain' and 'perDay' at least 1"));
        LifeCheck.Demand(Stamina >= 0 && Seconds is >= 1 and <= 600, Tr("rules.faith: 'stamina' not negative, 'seconds' from 1 to 600"));
    }
}
