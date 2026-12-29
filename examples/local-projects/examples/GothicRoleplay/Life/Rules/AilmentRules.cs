using System.Text.Json.Serialization;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.ailments: wounds after a hard fight and fever after bad food. They slow the return of stamina.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AilmentRules
{
    /// <summary>A strike that leaves less than this share of health (0-1) wounds.</summary>
    public double WoundBelow { get; init; } = 0.2;
    /// <summary>So many minutes of playing until it heals by itself.</summary>
    public int WoundMinutes { get; init; } = 60;
    public int FeverMinutes { get; init; } = 40;
    /// <summary>Food that can give fever → chance from 0 to 1.</summary>
    public Dictionary<string, double> Risky { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>How many times faster stamina returns to the wounded or ill.</summary>
    public double Rest { get; init; } = 0.6;

    public double RiskOf(string item) => Risky.FirstOrDefault(risk => risk.Key.Equals(item, StringComparison.OrdinalIgnoreCase)).Value;

    internal void Check() => LifeCheck.Demand(
        WoundBelow is >= 0 and <= 1 && WoundMinutes >= 1 && FeverMinutes >= 1 && Rest > 0 && Risky.Values.All(chance => chance is >= 0 and <= 1),
        Tr("rules.ailments: shares and chances from 0 to 1, times at least 1, 'rest' greater than zero"));
}
