using System.Text.Json.Serialization;

namespace GothicRoleplay.Missions;

/// <summary>
/// Work of players on a field: with a tool in hand they improve the soil for their stamina, and on better soil things grow
/// back faster. The state of the soil goes from 0 to 100, and at 50 everything grows as "respawnSeconds" says.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record FieldWork
{
    /// <summary>Name of the field above the bar of the soil.</summary>
    public string Title { get; init; } = "";

    /// <summary>The tool from items.json that has to be used on the field, e.g. ITMI_RAKE.</summary>
    public string Tool { get; init; } = "";

    /// <summary>Work counts this far (cm) from a point of the field.</summary>
    public double Reach { get; init; } = 350;

    /// <summary>Time of one round of work.</summary>
    public double Seconds { get; init; } = 4;

    /// <summary>Stamina one round costs.</summary>
    public double Stamina { get; init; } = 4;

    /// <summary>Points of soil one round adds.</summary>
    public double Gain { get; init; } = 2;

    /// <summary>Points of soil lost in a real hour.</summary>
    public double WearPerHour { get; init; } = 10;

    /// <summary>Points of soil lost with every gathered piece.</summary>
    public double WearPerPiece { get; init; } = 0.5;

    /// <summary>NPC workers of the field keep its soil at least at this level; more needs players.</summary>
    public double WorkersKeep { get; init; } = 50;

    /// <summary>How many times faster things grow on the worst soil (0).</summary>
    public double WorstGrowth { get; init; } = 0.5;

    /// <summary>How many times faster things grow on the best soil (100).</summary>
    public double BestGrowth { get; init; } = 2;

    /// <summary>What a player gets for a round; missing: nothing but better soil.</summary>
    public Life.WorkPay? Pay { get; init; }

    /// <returns>What is wrong; null: nothing.</returns>
    public string? Problem()
    {
        if (Title.Length == 0 || Tool.Length == 0)
        {
            return Tr("'work' needs 'title' and 'tool'");
        }

        if (Seconds is < 0.5 or > 600 || Reach <= 0 || Gain <= 0 || Stamina < 0)
        {
            return Tr("'work': 'seconds' from 0.5 to 600, 'reach' and 'gain' greater than zero, 'stamina' not negative");
        }

        if (WearPerHour < 0 || WearPerPiece < 0 || WorkersKeep is < 0 or > FieldSoil.Best)
        {
            return Tr("'work': 'wearPerHour' and 'wearPerPiece' cannot be negative, 'workersKeep' from 0 to 100");
        }

        return WorstGrowth is < 0 or > 1 || BestGrowth is < 1 or > 100
            ? Tr("'work': 'worstGrowth' from 0 to 1, 'bestGrowth' from 1 to 100")
            : null;
    }
}
