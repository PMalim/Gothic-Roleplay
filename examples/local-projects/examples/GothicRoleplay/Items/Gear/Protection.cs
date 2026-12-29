using System.Text.Json.Serialization;

namespace GothicRoleplay.Items.Gear;

/// <summary>What the worn things protect from and how much.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Protection
{
    public int Edge { get; init; }
    public int Blunt { get; init; }
    public int Point { get; init; }
    public int Fire { get; init; }
    public int Magic { get; init; }

    public int Against(DamageKind kind) => kind switch
    {
        DamageKind.Edge => Edge,
        DamageKind.Blunt => Blunt,
        DamageKind.Point => Point,
        DamageKind.Fire => Fire,
        _ => Magic,
    };

    public static Protection From(Func<DamageKind, int> read) => new()
    {
        Edge = read(DamageKind.Edge),
        Blunt = read(DamageKind.Blunt),
        Point = read(DamageKind.Point),
        Fire = read(DamageKind.Fire),
        Magic = read(DamageKind.Magic),
    };
}
