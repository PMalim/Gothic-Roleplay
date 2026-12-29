using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Missions;

/// <summary>
/// One mission from missions.json: what has to be done and what one gets for it. A dialogue gives and receives it, with the
/// actions "startMission" and "finishMission".
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MissionDefinition
{
    public string Title { get; init; } = "";

    /// <summary>Description in the journal while in progress and afterwards.</summary>
    public string Journal { get; init; } = "";
    public string JournalDone { get; init; } = "";

    /// <summary>Item → how many to hand in.</summary>
    public Dictionary<string, int> Needs { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whom to defeat.</summary>
    public List<MissionKills> Kills { get; init; } = [];

    /// <summary>What to make at a station.</summary>
    public List<MissionCraft> Crafts { get; init; } = [];

    /// <summary>Things hidden in the world for this player only.</summary>
    public List<MissionFind> Finds { get; init; } = [];

    /// <summary>A dialogue to hold → description of the task in the journal.</summary>
    public Dictionary<string, string> Tasks { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The field from "fields" where the things to gather grow. It grows without the mission too.</summary>
    public string Field { get; init; } = "";

    public MissionReward Reward { get; init; } = new();

    /// <summary>How many times and how often it can be done; null: once.</summary>
    public RepeatRule? Repeat { get; init; }
}

/// <summary>The goal "defeat": the key of a character, a profession or a faction.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MissionKills
{
    public string Target { get; init; } = "";

    /// <summary>Name of the goal in the journal.</summary>
    public string Name { get; init; } = "";

    public int Count { get; init; } = 1;
}
