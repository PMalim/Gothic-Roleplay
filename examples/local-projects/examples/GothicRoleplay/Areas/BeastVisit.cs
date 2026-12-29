using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Areas;

/// <summary>
/// Beasts that some day, at a random time within the given hours, come to an area. Dialogues can ask whether they are here
/// (the requirement "beasts") and pay for the killed ones (the requirement "bounty" and the action "payBounty").
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BeastVisit
{
    private const string BountyPrefix = "bounty:";

    public string Name { get; init; } = "";
    /// <summary>Who comes and how many of them.</summary>
    public Dictionary<string, int> Who { get; init; } = [];
    /// <summary>A block of the kind Mob used instead of their own behaviours; empty: their own ones.</summary>
    public string Scheme { get; init; } = "";
    /// <summary>In the game, "from" and "to"; they may pass midnight.</summary>
    public string[] Hours { get; init; } = ["20:00", "04:00"];
    /// <summary>Chance (0-1) that they come on a given day.</summary>
    public double Chance { get; init; } = 0.5;
    /// <summary>So many players have to be on that land or near it. Zero: they come anyway.</summary>
    public int Players { get; init; } = 1;
    /// <summary>After so many real minutes those still alive go away.</summary>
    public double Minutes { get; init; } = 20;
    /// <summary>Message for the players nearby.</summary>
    public string StartText { get; init; } = "";
    /// <summary>What a dialogue with "payBounty" gives for every killed one.</summary>
    public int Gold { get; init; }
    public int Reputation { get; init; }

    [JsonIgnore]
    public int From => Schedule.ParseMinutes(Hours[0]) % VisitPlan.Day;

    [JsonIgnore]
    public int To => Schedule.ParseMinutes(Hours[1]) % VisitPlan.Day;

    /// <summary>Under this name the memory of a player keeps how many killed ones have not been paid for.</summary>
    public static string BountyFact(string visit) => BountyPrefix + visit;

    internal void Check(RuleCatalog catalog, BlockBook blocks)
    {
        LifeCheck.Demand(Name.Length > 0, Tr("needs 'name'"));
        LifeCheck.Demand(Who.Count > 0 && Who.Values.All(count => count >= 1) && Who.Values.Sum() <= BeastPack.MostBeasts, Tr($"'who' needs from 1 to {BeastPack.MostBeasts} beasts altogether"));
        foreach (string who in Who.Keys)
        {
            catalog.DemandNpc(who);
        }

        LifeCheck.Demand(Hours.Length == 2 && Hours.All(IsHour), Tr("'hours' must look like [\"20:00\", \"04:00\"]"));
        LifeCheck.Demand(Chance is >= 0 and <= 1 && Minutes > 0 && Players >= 0, Tr("'chance' from 0 to 1, 'minutes' greater than zero, 'players' not negative"));
        LifeCheck.Demand(Gold >= 0 && Reputation >= 0, Tr("'gold' and 'reputation' cannot be negative"));
        LifeCheck.Demand(Scheme.Length == 0 || blocks.Find(Scheme)?.Kind == BehaviorKind.Mob, Tr($"there is no fight scheme '{Scheme}' (blocks.json, kind Mob)"));
    }

    private static bool IsHour(string hour)
    {
        try
        {
            Schedule.ParseMinutes(hour);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
