using System.Text.Json.Serialization;

namespace GothicRoleplay.Generation;

/// <summary>settings.json → factions: how one faction of NPCs treats another one, or players who have no guild it knows.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Relation>))]
public enum Relation { Neutral, Friend, Hostile, Fear, Hunt }
