using System.Text.Json.Serialization;

namespace GothicRoleplay.Characters.Own;

/// <summary>Conditions of a behaviour written without a tree. A missing field is not checked.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class BehaviorWhen
{
    /// <summary>Uses this in its routine: an object (CHAIR), an item (ITMI_RAKE) or a pose (S_SIT).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Uses { get; init; }

    /// <summary>[from, to] in game time, e.g. ["20:00", "02:00"].</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Hours { get; init; }

    /// <summary>A player closer than this many metres.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PlayerWithin { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? PlayerArmed { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Attitude? Attitude { get; init; }

    /// <summary>Sees an enemy, or a brawl with its group is on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Enemy { get; init; }

    /// <summary>Somebody has just hit it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Attacked { get; init; }

    /// <summary>It has less than this percent of health left.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? HealthBelow { get; init; }

    /// <summary>Chance in percent, drawn at every occasion.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Chance { get; init; }

    public void Check()
    {
        if (Hours is not null)
        {
            Demand(Hours.Length == 2, Tr("'hours' are two hours: from and to"));
            foreach (string hour in Hours)
            {
                Schedule.ParseMinutes(hour);
            }
        }

        Demand(PlayerWithin is null or > 0, Tr("'playerWithin' must be greater than zero"));
        Demand(HealthBelow is null or (> 0 and <= 100), Tr("'healthBelow' is a percentage from 1 to 100"));
        Demand(Chance is null or (> 0 and <= 100), Tr("'chance' is a percentage from 1 to 100"));
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
