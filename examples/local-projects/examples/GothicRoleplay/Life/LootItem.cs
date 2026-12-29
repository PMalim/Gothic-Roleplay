using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>Something that can be got from work or from a killed animal.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LootItem
{
    public string Item { get; init; } = "";
    public int Amount { get; init; } = 1;
    /// <summary>From 0 to 1.</summary>
    public double Chance { get; init; } = 1;
    /// <summary>A fact the player has to know (the action "remember"), e.g. how to skin animals. Empty: everybody gets it.</summary>
    public string Fact { get; init; } = "";

    public bool Falls(Func<string, bool> knows, double roll) => roll < Chance && (Fact.Length == 0 || knows(Fact));

    internal void Check(RuleCatalog catalog)
    {
        RuleCatalog.Demand([Item], catalog.Items, Tr("item"));
        LifeCheck.Demand(Item.Length > 0 && Amount >= 1 && Chance is > 0 and <= 1, Tr($"loot '{Item}': 'amount' at least 1 and 'chance' above 0, up to 1"));
    }
}

/// <summary>Who pays for work and how much for one round.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record WorkPay
{
    /// <summary>The community that pays. The gold waits until the player asks for it in a dialogue (the action "payWage").</summary>
    public string Community { get; init; } = "";
    public int Gold { get; init; }
    public int Experience { get; init; }

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Gold >= 0 && Experience >= 0, Tr("'pay': 'gold' and 'experience' cannot be negative"));
        LifeCheck.Demand(Gold == 0 || Community.Length > 0, Tr("'pay': gold needs a 'community' that pays it"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
    }
}
