using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>A guarded passage. Whoever does not meet "open" is turned back by the nearest guard; without guards it stands open.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Gate
{
    /// <summary>A guard further than this (cm) from the gate does not watch it.</summary>
    public const double GuardRadius = 1500;

    public string Title { get; init; } = "";
    /// <summary>Whoever of them is alive and near watches the gate.</summary>
    public List<string> Guards { get; init; } = [];
    /// <summary>The middle of the passage.</summary>
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    /// <summary>The direction that leads in.</summary>
    public float Angle { get; init; }
    /// <summary>Half of the width of the passage (cm).</summary>
    public double Reach { get; init; } = 450;
    /// <summary>Where the player is sent back to.</summary>
    public PointDef Back { get; init; } = new();
    /// <summary>Who may go in, as in dialogues. The guard is the speaker.</summary>
    public Requirement Open { get; init; } = Requirement.None;
    /// <summary>What the guard says.</summary>
    public string Stop { get; init; } = "";
    /// <summary>A message on the screen: how to get in.</summary>
    public string Hint { get; init; } = "";

    [JsonIgnore]
    public Position Position => new(X, Y, Z);

    public bool Covers(Position place) =>
        Math.Abs(place.Y - Y) <= 400 && Math.Sqrt(Math.Pow(place.X - X, 2) + Math.Pow(place.Z - Z, 2)) <= Reach;

    public bool IsInside(Position place)
    {
        double angle = Angle * Math.PI / 180;
        return (place.X - X) * Math.Sin(angle) + (place.Z - Z) * Math.Cos(angle) > 0;
    }

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Title.Length > 0 && Stop.Length > 0 && Reach > 0, Tr("needs 'title', 'stop', and 'reach' greater than zero"));
        LifeCheck.Demand(Guards.Count > 0, Tr("needs 'guards'"));
        Guards.ForEach(catalog.DemandNpc);
        LifeCheck.Demand(!IsInside(Back.ToPosition()), Tr("'back' lies behind the gate"));
        Open.Check(catalog);
    }
}
