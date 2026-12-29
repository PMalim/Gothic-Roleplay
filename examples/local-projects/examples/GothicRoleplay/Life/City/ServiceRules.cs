using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.service: what players in the guard may do to other players.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ServiceRules
{
    public List<string> Guilds { get; init; } = ["GIL_MIL", "GIL_PAL"];
    /// <summary>They only have power on its land, and fines are paid to its leader.</summary>
    public string Community { get; init; } = "FAC_KHORINIS";
    /// <summary>The highest fine at once.</summary>
    public int Fine { get; init; } = 100;
    /// <summary>One guard may fine the same person again after so many real minutes.</summary>
    public double Minutes { get; init; } = 10;

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Fine >= 1 && Minutes >= 0, Tr("rules.service: 'fine' must be at least 1 and 'minutes' not negative"));
        RuleCatalog.Demand(Guilds, catalog.Guilds, Tr("guild"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
    }
}
