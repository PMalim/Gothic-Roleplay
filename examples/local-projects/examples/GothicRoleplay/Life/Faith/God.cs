using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>How the window at a shrine looks: its colours and its sign.</summary>
public enum GodStyle
{
    Innos,
    Adanos,
    Beliar,
}

/// <summary>life.json, gods: one of the gods a player can follow. Whoever follows one cannot follow the others.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record God
{
    public string Name { get; init; } = "";
    /// <summary>A line under the name, e.g. "God of fire and light".</summary>
    public string Title { get; init; } = "";
    /// <summary>What a visitor of the shrine reads.</summary>
    public string Text { get; init; } = "";
    public GodStyle Style { get; init; }
    /// <summary>Statues of the world that belong to this god, e.g. INNOS_NW_MISC_01.ASC.</summary>
    public List<string> Statues { get; init; } = [];
    /// <summary>The bonus from items.json after every prayer.</summary>
    public string Blessing { get; init; } = "";
    /// <summary>What faith gives for as long as it lasts, from the easiest.</summary>
    public List<FaithPerk> Perks { get; init; } = [];

    internal void Check(FaithRules rules, RuleCatalog catalog)
    {
        LifeCheck.Demand(Name.Length > 0 && Perks.Count > 0, Tr("needs 'name' and 'perks'"));
        LifeCheck.Demand(Perks.TrueForAll(perk => perk.Faith >= 1 && perk.Faith <= rules.Most), Tr($"'faith' of a perk from 1 to {rules.Most}"));
        LifeCheck.Demand(Perks.Zip(Perks.Skip(1)).All(pair => pair.First.Faith < pair.Second.Faith), Tr("every next perk needs more 'faith' than the one before"));
        RuleCatalog.Demand([Blessing, .. Perks.Select(perk => perk.Bonus)], catalog.Book.Bonuses.Keys, Tr("bonus"));
    }
}

/// <summary>A lasting gift of a god. The time of the bonus does not count: it works as long as the faith is strong enough.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record FaithPerk
{
    /// <summary>So much faith is needed.</summary>
    public int Faith { get; init; }
    /// <summary>A bonus from items.json.</summary>
    public string Bonus { get; init; } = "";
}
