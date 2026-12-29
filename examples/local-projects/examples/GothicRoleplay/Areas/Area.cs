using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Life;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Areas;

/// <summary>
/// A piece of land drawn on the map: the border of a farm or a part of it, e.g. one field. What grows there is in
/// missions.json, "fields", which point here with "area".
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Area
{
    public const int FewestPoints = 3;
    public const int MostPoints = 200;

    public string Name { get; init; } = "";
    /// <summary>Whose land it is; empty: of the area around it.</summary>
    public string Community { get; init; } = "";
    /// <summary>The area this one lies in; empty: it is a border of its own.</summary>
    public string Inside { get; init; } = "";
    /// <summary>The outline: points [x, z] in order.</summary>
    public List<float[]> Shape { get; init; } = [];
    /// <summary>Usual height of the ground, so that beasts do not appear on a roof or in a cave.</summary>
    public float Ground { get; init; }
    /// <summary>Only from this height; missing: any.</summary>
    public float? MinY { get; init; }
    /// <summary>Only up to this height; missing: any.</summary>
    public float? MaxY { get; init; }
    /// <summary>Beasts that sometimes come here. The id has to be unique among all areas.</summary>
    public Dictionary<string, BeastVisit> Beasts { get; init; } = [];

    /// <param name="margin">Extra room (cm) around the edge.</param>
    public bool Contains(Position place, float margin = 0) =>
        (MinY is not { } low || place.Y >= low - margin)
        && (MaxY is not { } high || place.Y <= high + margin)
        && DistanceTo(place) <= margin;

    /// <summary>On the map (cm); zero inside.</summary>
    public double DistanceTo(Position place) =>
        AreaShape.Contains(Shape, place.X, place.Z) ? 0 : AreaShape.DistanceToEdge(Shape, place.X, place.Z);

    internal void Check(RuleCatalog catalog, BlockBook blocks)
    {
        LifeCheck.Demand(Name.Length > 0, Tr("needs 'name'"));
        LifeCheck.Demand(Shape.Count is >= FewestPoints and <= MostPoints && Shape.TrueForAll(point => point.Length == 2 && point.All(float.IsFinite)), Tr($"the outline needs from {FewestPoints} to {MostPoints} points [x, z]"));
        LifeCheck.Demand(AreaShape.SizeOf(Shape) > 0, Tr("the outline has no surface"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
        foreach ((string id, BeastVisit visit) in Beasts)
        {
            LifeCheck.Within($"beasts.{id}", () => visit.Check(catalog, blocks));
        }
    }
}
