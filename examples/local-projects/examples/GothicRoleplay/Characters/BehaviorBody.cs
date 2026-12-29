using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Characters.Own;

namespace GothicRoleplay.Characters;

/// <summary>
/// What a character does: a ready tree (<see cref="Tree"/> with the parameters <see cref="With"/>) or a list "when → what,
/// step by step" (<see cref="When"/> and <see cref="Do"/>). Shared by blocks and behaviours of a single character.
/// </summary>
public abstract class BehaviorBody
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }

    /// <summary>A tree from behaviors/trees.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tree { get; init; }

    /// <summary>Parameters of the tree, e.g. lines: "talkLines" → a list of texts.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, JsonElement>? With { get; init; }

    /// <summary>Conditions; all of them must be met.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BehaviorWhen? When { get; init; }

    /// <summary>Steps from top to bottom.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<BehaviorStep>? Do { get; init; }

    /// <summary>
    /// At most every so many seconds. Zero: all the time while the conditions are met. Missing: every minute, but fight and
    /// flight all the time.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Every { get; init; }

    [JsonIgnore]
    public bool HasSteps => Do is { Count: > 0 };
}

/// <summary>The tab of the panel the block is in.</summary>
public enum BehaviorKind
{
    Fight,
    Weapon,
    Talk,
    Greeting,
    Day,
    /// <summary>A whole life of an animal or a monster: when it fights and what it does otherwise.</summary>
    Mob,
    Other,
}

/// <summary>A ready block from behaviors/blocks.json, to attach to any character.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class BehaviorBlock : BehaviorBody
{
    public BehaviorKind Kind { get; init; } = BehaviorKind.Other;

    /// <summary>In one sentence, what the character does then.</summary>
    public string About { get; init; } = "";
}

/// <summary>
/// One behaviour on the list of a character: an attached block (<see cref="Block"/>, where <see cref="BehaviorBody.With"/>
/// changes only the given parameters) or its own.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CharacterBehavior : BehaviorBody
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Block { get; init; }
}
