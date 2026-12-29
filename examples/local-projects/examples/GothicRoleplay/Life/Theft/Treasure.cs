using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>What lies in a chest of somebody else or in a lair. It fills up again after some time. The same chest is there for everybody.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Treasure
{
    public const int MostPins = 10;

    /// <summary>Pins of the lock; 0: it is not locked.</summary>
    public int Pins { get; init; }
    /// <summary>Whose it is: friends of this community use the chest, and it attacks a thief it hears. Empty: nobody's.</summary>
    public string Community { get; init; } = "";
    /// <summary>A key from "packs": as long as one of them lives, nobody opens the chest. Empty: unguarded.</summary>
    public string Pack { get; init; } = "";
    public List<LootItem> Loot { get; init; } = [];
    public int Experience { get; init; }
    public double RefillMinutes { get; init; } = 120;

    internal void Check(LifeBook book, RuleCatalog catalog)
    {
        LifeCheck.Demand(Pins is >= 0 and <= MostPins && RefillMinutes > 0 && Experience >= 0 && Loot.Count > 0, Tr($"a treasure needs 'loot', 'pins' from 0 to {MostPins}, and 'refillMinutes' greater than zero"));
        LifeCheck.Demand(Pack.Length == 0 || book.Packs.ContainsKey(Pack), Tr($"there is no pack '{Pack}'"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
        Loot.ForEach(item => item.Check(catalog));
    }
}
