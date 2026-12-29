using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

public enum EventKind
{
    /// <summary>Everything is cheaper on the markets of the community.</summary>
    Fair,
    /// <summary>The best hunters of that time get prizes.</summary>
    Hunt,
    /// <summary>Fights one against one, the winner goes on.</summary>
    Tournament,
}

/// <summary>Something that happens from time to time for all players.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TownEvent
{
    public EventKind Kind { get; init; }
    public string Name { get; init; } = "";
    public string Community { get; init; } = "";
    /// <summary>At most once in this many real hours, and only with so many players on the server.</summary>
    public double EveryHours { get; init; } = 6;
    public int Players { get; init; } = 1;
    /// <summary>A fair and a hunt last so long; before a tournament so much time is left to sign up.</summary>
    public double Minutes { get; init; } = 20;
    public string StartText { get; init; } = "";
    public string EndText { get; init; } = "";
    /// <summary>Only a fair: the multiplier of prices.</summary>
    public double Prices { get; init; } = 0.8;
    /// <summary>The first prize; the second is half of it and the third a quarter.</summary>
    public int Gold { get; init; }
    public int Experience { get; init; }
    /// <summary>Only a tournament: where the two fighters stand and how far from the middle they may go (cm).</summary>
    public List<PointDef> Corners { get; init; } = [];
    public double Ring { get; init; } = 900;

    /// <param name="place">0: the winner.</param>
    public int PrizeFor(int place) => place is >= 0 and <= 2 ? Gold >> place : 0;

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Name.Length > 0 && EveryHours > 0 && Minutes > 0 && Players >= 1, Tr("needs 'name', 'everyHours' and 'minutes' greater than zero, and 'players' at least 1"));
        LifeCheck.Demand(Prices is > 0 and <= 2 && Gold >= 0 && Experience >= 0, Tr("'prices' above 0, up to 2, rewards not negative"));
        LifeCheck.Demand(Kind != EventKind.Tournament || (Corners.Count == 2 && Ring > 0), Tr("a tournament needs two 'corners' and 'ring' greater than zero"));
        LifeCheck.Demand(Kind != EventKind.Fair || Community.Length > 0, Tr("a fair needs a 'community'"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
    }
}
