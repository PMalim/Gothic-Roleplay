namespace GothicRoleplay.Generation;

/// <summary>
/// A place in the world (behaviors/places.json): a house, a field, a campfire, a patrol point, a pasture, a den… It has
/// <c>slots</c> for characters (e.g. a campfire: 4 people around, facing the middle). A character reserves a slot with the
/// node <c>UsePlace</c>, so two do not sit in one point ("smart object").
/// </summary>
public sealed class Place
{
    public string Id { get; init; } = "";
    public string Kind { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Radius { get; init; } = 150;
    public int Slots { get; init; } = 1;
    /// <summary>The angle a character faces on a slot (missing: to the middle, and with one slot no change).</summary>
    public float? Angle { get; init; }

    public Position Center => new(X, Y, Z);

    /// <summary>The point of a slot: the middle (1 slot) or a circle of the radius <see cref="Radius"/>.</summary>
    public Position SlotPosition(int slot)
    {
        if (Slots <= 1) return Center;
        double angle = 2 * Math.PI * slot / Slots;
        return new Position(X + (float)(Math.Sin(angle) * Radius), Y, Z + (float)(Math.Cos(angle) * Radius));
    }
}

public sealed class PlaceFile
{
    public List<Place> Places { get; init; } = [];
}
