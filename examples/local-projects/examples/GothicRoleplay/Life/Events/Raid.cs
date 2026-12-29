using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>An attack on a community. Players who drive it off are rewarded; otherwise its markets have less for some time.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Raid
{
    public string Name { get; init; } = "";
    public string Community { get; init; } = "";
    /// <summary>Who attacks and how many of them.</summary>
    public Dictionary<string, int> Who { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Where they come from; they stop there.</summary>
    public PointDef Place { get; init; } = new();
    /// <summary>At most once in this many real hours, and only with so many players on the land.</summary>
    public double EveryHours { get; init; } = 3;
    public int Players { get; init; } = 1;
    /// <summary>So much time to drive them off.</summary>
    public double Minutes { get; init; } = 8;
    public string StartText { get; init; } = "";
    public string WonText { get; init; } = "";
    public string LostText { get; init; } = "";
    public int Gold { get; init; }
    public int Experience { get; init; }
    public int Reputation { get; init; }
    /// <summary>After a lost fight: how long the markets lack goods, what part of them is left and how prices grow.</summary>
    public double ShortageHours { get; init; } = 2;
    public double GoodsLeft { get; init; } = 0.4;
    public double Prices { get; init; } = 1.5;

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Name.Length > 0 && Community.Length > 0, Tr("needs 'name' and 'community'"));
        RuleCatalog.Demand([Community], catalog.Communities, Tr("community"));
        LifeCheck.Demand(Who.Count > 0 && Who.Values.All(count => count is >= 1 and <= 12), Tr("'who' needs attackers, each from 1 to 12"));
        foreach (string who in Who.Keys)
        {
            catalog.DemandNpc(who);
        }

        LifeCheck.Demand(EveryHours > 0 && Minutes > 0 && Players >= 1 && ShortageHours >= 0, Tr("'everyHours' and 'minutes' must be greater than zero, 'players' at least 1"));
        LifeCheck.Demand(GoodsLeft is >= 0 and <= 1 && Prices >= 1 && Gold >= 0 && Experience >= 0, Tr("'goodsLeft' from 0 to 1, 'prices' at least 1, rewards not negative"));
    }
}
