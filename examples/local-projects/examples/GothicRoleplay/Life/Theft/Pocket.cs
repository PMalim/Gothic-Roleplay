using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>What a thief finds in the pocket of a character. The key in life.json is the character.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Pocket
{
    /// <summary>With this dexterity the chance is even.</summary>
    public int Dexterity { get; init; } = 20;
    public int Experience { get; init; } = 20;
    public List<LootItem> Loot { get; init; } = [];

    /// <summary>When the pocket was emptied by this player.</summary>
    public static string TakenFact(string npc) => $"pocket:{npc}";

    internal void Check(string npc, RuleCatalog catalog)
    {
        catalog.DemandNpc(npc);
        LifeCheck.Demand(Dexterity >= 0 && Experience >= 0 && Loot.Count > 0, Tr("needs 'loot', and 'dexterity' and 'experience' cannot be negative"));
        Loot.ForEach(item => item.Check(catalog));
    }
}
