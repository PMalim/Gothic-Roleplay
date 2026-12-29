using System.Reflection;
using System.Text.Json.Serialization;

namespace GothicRoleplay.Characters.Own;

/// <summary>One step of an own behaviour. Exactly one field is filled.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class BehaviorStep
{
    private static readonly PropertyInfo[] Kinds = typeof(BehaviorStep).GetProperties();

    /// <summary>Says one of these lines.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Say { get; init; }

    /// <summary>A move from the game, e.g. T_GREETNOV.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Animation { get; init; }

    /// <summary>Waits so many seconds.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Wait { get; init; }

    /// <summary>Turns to the player.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LookAtPlayer { get; init; }

    /// <summary>Goes to a place from places.json.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GoTo { get; init; }

    /// <summary>Walks around within this many metres.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Wander { get; init; }

    /// <summary>Uses an item held in hand, e.g. ITMI_BROOM. Gets it by itself.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UseItem { get; init; }

    /// <summary>Calls its own people for help.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? CallHelp { get; init; }

    /// <summary>Fights the enemy as long as it sees them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Fight { get; init; }

    /// <summary>Flees from the threat.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Flee { get; init; }

    /// <summary>Sheathes the weapon.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Sheathe { get; init; }

    /// <summary>Does what the tree with this name does.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tree { get; init; }

    public void Check()
    {
        int filled = Kinds.Count(kind => kind.GetValue(this) is not null);
        if (filled != 1)
        {
            throw new InvalidDataException(Tr("every step in 'do' does exactly one thing"));
        }

        if (Kinds.Any(kind => kind.GetValue(this) is false))
        {
            throw new InvalidDataException(Tr("the step can only have 'true'; remove it when not needed"));
        }

        if (Say is { } lines && (lines.Count == 0 || lines.Exists(string.IsNullOrWhiteSpace)))
        {
            throw new InvalidDataException(Tr("the 'say' step has no words"));
        }

        if (Wait is <= 0 || Wander is <= 0)
        {
            throw new InvalidDataException(Tr("'wait' and 'wander' must be greater than zero"));
        }
    }
}
