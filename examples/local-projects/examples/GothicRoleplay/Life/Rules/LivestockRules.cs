using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.livestock: animals that belong to a farm ("community" of a pack).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LivestockRules
{
    /// <summary>What the animals eat.</summary>
    public List<string> Food { get; init; } = ["ITPL_BEET", "ITFO_APPLE"];
    /// <summary>From this reputation the farm lets a player lead an animal away. Killing one needs a friend.</summary>
    public int TakeAt { get; init; } = 15;
    /// <summary>Reputation for feeding a hungry animal.</summary>
    public int Feed { get; init; } = 1;
    /// <summary>Feeding alone never gives more reputation than this.</summary>
    public int FeedLimit { get; init; } = 30;
    /// <summary>A fed animal is hungry again after so many real minutes.</summary>
    public double HungryAfterMinutes { get; init; } = 30;
    /// <summary>Fine for hurting an animal of the farm.</summary>
    public int Fine { get; init; } = 60;
    /// <summary>Reputation when nobody has seen the killing, but the farm knows who led the animal away.</summary>
    public int Missing { get; init; } = -10;
    /// <summary>An animal further (cm) from whom it follows goes back to its herd.</summary>
    public double LostAt { get; init; } = 3000;

    public bool MayTake(Standing standing) => standing.Attitude == Attitude.Friend || (standing.Attitude == Attitude.Neutral && standing.Score >= TakeAt);

    public static bool MayKill(Standing standing) => standing.Attitude == Attitude.Friend;

    /// <summary>Somebody disliked can win the farm over again; an enemy is not let near.</summary>
    public static bool MayFeed(Standing standing) => standing.Attitude < Attitude.Hostile;

    public int GainFor(Standing standing) => Math.Clamp(FeedLimit - standing.Score, 0, Feed);

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Feed >= 0 && Fine >= 0 && Missing <= 0, Tr("rules.livestock: 'feed' and 'fine' cannot be negative, 'missing' cannot be positive"));
        LifeCheck.Demand(HungryAfterMinutes > 0 && LostAt > 0, Tr("rules.livestock: 'hungryAfterMinutes' and 'lostAt' must be greater than zero"));
        RuleCatalog.Demand(Food, catalog.Items, Tr("item"));
    }
}
