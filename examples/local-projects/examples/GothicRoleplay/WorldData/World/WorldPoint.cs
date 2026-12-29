namespace GothicRoleplay.WorldData;

/// <summary>A named point of the world: a waypoint or a freepoint. The angle in degrees, 0 = the Z axis.</summary>
public sealed record WorldPoint(string Name, float X, float Y, float Z, float Angle)
{
    public float DistanceTo(WorldPoint other) =>
        MathF.Sqrt((X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y) + (Z - other.Z) * (Z - other.Z));
}

/// <summary>
/// An object that can be used. Scheme: the beginning of the model name, e.g. BSANVIL. Model: the whole name, e.g.
/// BSANVIL_OC.MDS.
/// </summary>
public sealed record WorldStation(string Scheme, float X, float Y, float Z, string Model = "");
