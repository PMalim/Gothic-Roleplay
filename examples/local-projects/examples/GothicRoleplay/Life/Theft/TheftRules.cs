using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules.theft: picking pockets and locks.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TheftRules
{
    /// <summary>The chance with exactly the dexterity a pocket needs, and how much every point more or less changes it.</summary>
    public double Chance { get; init; } = 0.5;
    public double PerPoint { get; init; } = 0.02;
    /// <summary>An emptied pocket fills up after so many real hours.</summary>
    public double PocketHours { get; init; } = 12;
    public int PocketFine { get; init; } = 40;
    /// <summary>Affinity of somebody who has felt a hand in their pocket.</summary>
    public int Affinity { get; init; } = -25;
    public string Pick { get; init; } = "ITKE_LOCKPICK";
    /// <summary>The chance that a wrong turn breaks the pick at dexterity 0; every point takes one percent of it away.</summary>
    public double Break { get; init; } = 0.8;
    public int LockFine { get; init; } = 60;
    /// <summary>After so many real minutes a chest of the world is locked and full again.</summary>
    public double StoreMinutes { get; init; } = 360;
    /// <summary>Somebody awake this close (cm) notices a thief at a chest.</summary>
    public double Hearing { get; init; } = 600;

    public double ChanceFor(int dexterity, int needed) => Math.Clamp(Chance + (dexterity - needed) * PerPoint, 0.05, 0.95);

    public double BreakFor(int dexterity) => Break * Math.Clamp(1 - dexterity / 100.0, 0.1, 1);

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Chance is > 0 and <= 1 && PerPoint >= 0 && Break is >= 0 and <= 1, Tr("rules.theft: 'chance' and 'break' from 0 to 1, 'perPoint' not negative"));
        LifeCheck.Demand(PocketHours >= 0 && PocketFine >= 0 && LockFine >= 0 && Hearing > 0 && StoreMinutes > 0, Tr("rules.theft: times and fines cannot be negative, 'hearing' and 'storeMinutes' must be greater than zero"));
        RuleCatalog.Demand([Pick], catalog.Items, Tr("item"));
    }
}
