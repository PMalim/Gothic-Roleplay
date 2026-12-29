using GothicRoleplay.Agents;
using GothicRoleplay.Relations;

namespace GothicRoleplay.Players;

/// <summary>Rest in a bed: who may use beds of a place, how long it takes and what it gives.</summary>
public sealed class BedRules
{
    /// <summary>So long the player has to lie (s).</summary>
    public double Seconds { get; init; } = 12;
    /// <summary>Bonus from items.json given after the rest.</summary>
    public string Bonus { get; init; } = "BONUS_RESTED";
    /// <summary>Reputation needed in the place the bed belongs to. Friends of the place may always rest.</summary>
    public int Reputation { get; init; } = 20;

    public bool Welcomes(Standing standing) =>
        standing.Attitude == Attitude.Friend || (standing.Attitude == Attitude.Neutral && standing.Score >= Reputation);

    public void Check()
    {
        if (Seconds is < 1 or > 600 || Reputation is < -RelationRules.Limit or > RelationRules.Limit)
        {
            throw new InvalidDataException(Tr("settings.json, bed: 'seconds' from 1 to 600, 'reputation' within the limits of relations."));
        }
    }
}

/// <summary>A player lying in a bed, still before the bonus.</summary>
public sealed record BedRest(Position At, TimeSpan DoneAt)
{
    /// <summary>Whoever is further away (cm) has got up.</summary>
    private const float Range = 150;

    public bool IsBroken(Position position) => position.DistanceTo(At).Centimeters > Range;
}
