using System.Text.Json.Serialization;

namespace GothicRoleplay.Missions;

/// <summary>
/// A thing hidden in the world for a mission. Only the player with that mission sees it lying there and only they can
/// pick it up, once. It has to be in "needs" too, and then only as many count as the player found.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MissionFind
{
    public string Item { get; init; } = "";
    /// <summary>The model of the game seen on the ground, e.g. ITFO_WINE.3DS.</summary>
    public string Model { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
    /// <summary>It can be picked up from this far (cm).</summary>
    public double Reach { get; init; } = 150;
    /// <summary>Who guards it; missing: nobody.</summary>
    public MissionGuard? Guard { get; init; }

    [JsonIgnore]
    public Position Position => new(X, Y, Z);
}

/// <summary>Stands by the hidden thing when the player with the mission comes near. Killed, it does not return.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MissionGuard
{
    /// <summary>A character from npcs/, e.g. npc:skolo.</summary>
    public string Who { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }

    [JsonIgnore]
    public Position Position => new(X, Y, Z);
}

/// <summary>The goal "craft": a recipe from crafting.json. Only pieces made during the mission count.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record MissionCraft
{
    public string Recipe { get; init; } = "";

    /// <summary>Name of the goal in the journal.</summary>
    public string Name { get; init; } = "";

    public int Count { get; init; } = 1;
}
