using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>What a hunter gets from an animal. The key in life.json is its body from the game, e.g. WOLF, or one character.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BeastPrey
{
    public int Experience { get; init; }
    public List<LootItem> Loot { get; init; } = [];

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Experience >= 0, Tr("'experience' cannot be negative"));
        Loot.ForEach(item => item.Check(catalog));
    }
}
