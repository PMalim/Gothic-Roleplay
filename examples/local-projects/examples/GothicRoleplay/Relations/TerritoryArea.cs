namespace GothicRoleplay.Relations;

/// <summary>A round piece of land (cm). The heights tell apart places above each other, e.g. a town and its sewers.</summary>
public sealed record TerritoryArea
{
    public float X { get; init; }
    public float Z { get; init; }
    public float Radius { get; init; }
    public float? MinY { get; init; }
    public float? MaxY { get; init; }

    /// <param name="margin">Extra room (cm) around the edge.</param>
    public bool Contains(Position place, float margin = 0)
    {
        float x = place.X - X;
        float z = place.Z - Z;
        float reach = Radius + margin;
        return x * x + z * z <= reach * reach
            && (MinY is not { } low || place.Y >= low - margin)
            && (MaxY is not { } high || place.Y <= high + margin);
    }
}
