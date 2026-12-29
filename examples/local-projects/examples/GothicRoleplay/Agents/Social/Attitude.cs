using System.Text.Json.Serialization;

namespace GothicRoleplay.Agents;

/// <summary>
/// How NPCs treat a player, from the best. On an NPC's blackboard: <c>player.attitude</c> (lower case).
/// <list type="bullet">
/// <item><see cref="Friend"/>: greets, sells cheaper.</item>
/// <item><see cref="Cold"/>: talks, but reluctantly.</item>
/// <item><see cref="Hostile"/>: does not talk and attacks at the sight of a drawn weapon, without a warning.</item>
/// <item><see cref="Attack"/>: a fight is on.</item>
/// </list>
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<Attitude>))]
public enum Attitude { Friend, Neutral, Cold, Hostile, Attack }
