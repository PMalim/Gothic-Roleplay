using System.Text.Json.Serialization;

namespace GothicRoleplay.Missions;

/// <summary>A field: places in the world where items grow by themselves. Shared by all, anybody can gather.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ItemField
{
    public string Item { get; init; } = "";

    /// <summary>
    /// A gathered piece grows back after this many seconds. With "workers" only the time when one of them works there
    /// counts.
    /// </summary>
    public double RespawnSeconds { get; init; } = 600;

    /// <summary>Who tends the field: keys of characters, professions or factions. Empty: it grows by itself.</summary>
    public List<string> Workers { get; init; } = [];

    /// <summary>
    /// A worker is one whose routine now has a place no further than this (cm) from the field, and who is already there.
    /// </summary>
    public double WorkRadius { get; init; } = 600;

    /// <summary>Points [x, y, z].</summary>
    public List<float[]> Points { get; init; } = [];

    /// <summary>
    /// The community the field belongs to. Whoever gathers here without its work or friendship steals. Empty: anybody can.
    /// </summary>
    public string Owner { get; init; } = "";

    /// <summary>The area from areas.json this field lies in; empty: only the points count.</summary>
    public string Area { get; init; } = "";

    /// <summary>What players can do for the soil here; missing: nothing, the field always grows at the same pace.</summary>
    public FieldWork? Work { get; init; }

    /// <summary>The outline of that area; null: none.</summary>
    [JsonIgnore]
    public Areas.Area? Land { get; internal set; }

    [JsonIgnore]
    public bool NeedsWorkers => Workers.Count > 0;

    public bool IsWorker(string key, string profession, string faction) => Workers.Exists(who =>
        Rules.NpcKey.Matches(key, who)
        || who.Equals(profession, StringComparison.OrdinalIgnoreCase)
        || who.Equals(faction, StringComparison.OrdinalIgnoreCase));

    public bool Covers(Position place) => DistanceTo(place) <= WorkRadius;

    /// <summary>Whether a player standing here can work on the soil: anywhere in the area, or near a point.</summary>
    public bool IsWorkedFrom(Position place) => Work is { } work && (Land is { } land ? land.Contains(place) : DistanceTo(place) <= work.Reach);

    /// <summary>To the outline of the area, or to the nearest point (cm).</summary>
    public double DistanceTo(Position place) => Land is { } land
        ? land.DistanceTo(place)
        : Points.Min(point => (double)new Position(point[0], point[1], point[2]).DistanceTo(place).Centimeters);
}
