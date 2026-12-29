using System.Reflection;
using System.Text.Json.Serialization;

namespace GothicRoleplay.Characters.Day;

/// <summary>
/// One step of a routine entry: what the character uses and for how long. Exactly one of the fields with <see
/// cref="KindAttribute"/> is filled, the rest are settings of the step. Steps repeat until the end of the entry.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DayStep
{
    [AttributeUsage(AttributeTargets.Property)]
    private sealed class KindAttribute : Attribute;

    private static readonly PropertyInfo[] Kinds = [.. typeof(DayStep).GetProperties().Where(field => field.IsDefined(typeof(KindAttribute)))];

    /// <summary>
    /// An object of the world: the beginning of the name of its MDS model, e.g. STOVE. The character takes the nearest one.
    /// </summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mob { get; init; }

    /// <summary>An item held in hand, e.g. ITMI_RAKE. The character gets it by itself.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Item { get; init; }

    /// <summary>
    /// A pose: a looped animation, e.g. S_SIT. Entry and exit are chosen by name (T_STAND_2_SIT, T_SIT_2_STAND).
    /// </summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Pose { get; init; }

    /// <summary>A move played once; of several a random one, e.g. T_PLUNDER.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Animation { get; init; }

    /// <summary>Strolls within this many metres.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Wander { get; init; }

    /// <summary>Says one of these lines.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Say { get; init; }

    /// <summary>Says something from the list "What it says at work" of its day block.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Chat { get; init; }

    /// <summary>Draws a weapon, e.g. for training.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? DrawWeapon { get; init; }

    /// <summary>Waits this many seconds: one number, or from and to.</summary>
    [Kind, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<double>? Wait { get; init; }

    /// <summary>How long (seconds): one number, or from and to. Missing: as long as usual.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<double>? Seconds { get; init; }

    /// <summary>State of the object or item from its animations S0, S1, S2… Missing: 1.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? State { get; init; }

    /// <summary>
    /// The pose when the object is missing or taken. Missing: skips this step, and stands when it is its only activity.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Otherwise { get; init; }

    /// <summary>Chance in percent to do this step in this round.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Chance { get; init; }

    /// <summary>The place of this step; missing: the place of the entry.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StepPlace? At { get; init; }

    /// <summary>What it uses: an object, an item or an animation. Null: only talks, walks or waits.</summary>
    [JsonIgnore]
    public string? Thing => Mob ?? Item ?? Pose ?? Animation?.FirstOrDefault();

    [JsonIgnore]
    public bool IsSleep => Mob?.StartsWith("BED", StringComparison.OrdinalIgnoreCase) == true || Pose?.Contains("SLEEP", StringComparison.OrdinalIgnoreCase) == true;

    public void Check()
    {
        Demand(Kinds.Count(kind => kind.GetValue(this) is not null) == 1, Tr("every step does exactly one thing"));
        Demand(Mob is not "" && Item is not "" && Pose is not "" && Otherwise is not "", Tr("the step does not say what the character uses"));
        Demand(Pose is null || DayThings.IsPose(Pose), Tr($"pose '{Pose}' is not a looped animation; their names start with S_"));
        Demand(Otherwise is null || (Mob is not null && DayThings.IsPose(Otherwise)), Tr("'otherwise' is an S_... pose for a step with an object"));
        Demand(Animation is null || (Animation.Count > 0 && !Animation.Exists(string.IsNullOrWhiteSpace)), Tr("the step with a move has no animation name"));
        Demand(Say is null || (Say.Count > 0 && !Say.Exists(string.IsNullOrWhiteSpace)), Tr("the 'say' step has no text"));
        Demand(Chat is not false && DrawWeapon is not false, Tr("the step can only have 'true'; remove it when not needed"));
        Demand(Wander is null or > 0, Tr("'wander' must be greater than zero"));
        Demand(IsTime(Wait) && IsTime(Seconds), Tr("the time is one number of seconds or from and to, greater than zero"));
        Demand(State is null or >= 0, Tr("'state' cannot be negative"));
        Demand(Chance is null or (> 0 and <= 100), Tr("'chance' is a percentage from 1 to 100"));
    }

    private static bool IsTime(List<double>? time) => time is null || (time.Count is 1 or 2 && time[0] > 0 && time[^1] >= time[0]);

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StepPlace
{
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
}
