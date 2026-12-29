using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using GothicRoleplay.Life;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Building;

public enum BuiltKind
{
    /// <summary>Only stands there, e.g. a barrel.</summary>
    Thing,
    /// <summary>Can be used, e.g. a bench or an anvil.</summary>
    Mob,
    /// <summary>Particles, e.g. smoke.</summary>
    Effect,
}

/// <summary>One object placed in the world with the F4 editor.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed partial record BuiltThing
{
    public const float SmallestScale = 0.1f;
    public const float LargestScale = 10;
    private const float WorldEdge = 500_000;

    public BuiltKind Kind { get; init; }
    /// <summary>A model or an effect of the game, e.g. NW_HARBOUR_BARREL_01.3DS or FIRE_SMOKE.PFX.</summary>
    public string Model { get; init; } = "";
    /// <summary>Shown above a mob; also a constant of the game, e.g. MOBNAME_BENCH.</summary>
    public string Name { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    /// <summary>Degrees around the vertical axis; 0: towards the Z axis.</summary>
    public float Yaw { get; init; }
    public float Pitch { get; init; }
    public float Roll { get; init; }
    public float Scale { get; init; } = 1;
    /// <summary>Nobody walks through it.</summary>
    public bool IsSolid { get; init; } = true;

    /// <summary>What crafting, beds and shrines look for.</summary>
    [JsonIgnore]
    public WorldStation Station => new(Model.Split('_', '.')[0], X, Y, Z, Model);

    public void Check()
    {
        LifeCheck.Demand(ModelName().IsMatch(Model), Tr($"'{Model}' is not a name of a model"));
        LifeCheck.Demand((Kind == BuiltKind.Effect) == Model.EndsWith(".PFX", StringComparison.Ordinal), Tr("an effect needs a .PFX name and only an effect can have it"));
        LifeCheck.Demand(Name.Length <= 40, Tr("'name' can have 40 characters"));
        LifeCheck.Demand(Scale is >= SmallestScale and <= LargestScale, Tr($"'scale' must be from {SmallestScale} to {LargestScale}"));
        LifeCheck.Demand(new[] { X, Y, Z }.All(value => Math.Abs(value) <= WorldEdge), Tr("it stands outside the world"));
        LifeCheck.Demand(new[] { Yaw, Pitch, Roll }.All(angle => Math.Abs(angle) <= 360), Tr("angles must be from -360 to 360"));
    }

    [GeneratedRegex(@"^[A-Z0-9_\-]{1,60}\.(3DS|MDS|ASC|PFX)$")]
    private static partial Regex ModelName();
}
