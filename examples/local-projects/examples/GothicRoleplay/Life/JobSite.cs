using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>
/// A place of work: a stump to saw, a rock to break, a bank to fish from. The left Ctrl starts the work, every round costs
/// stamina and gives loot and pay. A place used up needs time to recover.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JobSite
{
    public string Title { get; init; } = "";
    /// <summary>The caption near the place, e.g. "Saw the wood".</summary>
    public string Hint { get; init; } = "";
    /// <summary>An item the player has to carry; it is held in the hand.</summary>
    public string Tool { get; init; } = "";
    /// <summary>A set of animations from items.json or crafting.json.</summary>
    public string Animation { get; init; } = "";
    /// <summary>A model of the game placed there, e.g. NW_MISC_SIGN_01.3DS. Empty: the world already has something.</summary>
    public string Model { get; init; } = "";
    /// <summary>Places [x, y, z].</summary>
    public List<float[]> Points { get; init; } = [];
    public double Reach { get; init; } = 250;
    /// <summary>Time of one round.</summary>
    public double Seconds { get; init; } = 6;
    public double Stamina { get; init; } = 6;
    /// <summary>So many rounds until the place is used up.</summary>
    public int Rounds { get; init; } = 15;
    /// <summary>One round comes back after this many minutes.</summary>
    public double RecoverMinutes { get; init; } = 2;
    public WorkPay Pay { get; init; } = new();
    public List<LootItem> Loot { get; init; } = [];

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Title.Length > 0 && Hint.Length > 0, Tr("needs 'title' and 'hint'"));
        LifeCheck.Demand(Points.Count > 0 && Points.TrueForAll(point => point.Length == 3), Tr("needs points [x, y, z]"));
        LifeCheck.Demand(Reach > 0 && Seconds is >= 0.5 and <= 600 && Stamina >= 0 && Rounds >= 1 && RecoverMinutes > 0, Tr("'seconds' from 0.5 to 600, 'rounds' at least 1, 'reach' and 'recoverMinutes' greater than zero"));
        RuleCatalog.Demand([Animation], catalog.Book.Animations.Keys, Tr("animation"));
        RuleCatalog.Demand([Tool], catalog.Items, Tr("item"));
        Pay.Check(catalog);
        Loot.ForEach(item => item.Check(catalog));
    }
}

/// <summary>How much work is left at a place. Shared by all players; after a restart everything is full.</summary>
public sealed class JobStock
{
    private double used;
    private TimeSpan countedAt;

    public int Left(JobSite site, TimeSpan now)
    {
        used = Math.Max(0, used - (now - countedAt).TotalMinutes / site.RecoverMinutes);
        countedAt = now;
        return (int)Math.Floor(site.Rounds - used + 0.0001);
    }

    public bool TryUse(JobSite site, TimeSpan now)
    {
        if (Left(site, now) < 1)
        {
            return false;
        }

        used++;
        return true;
    }
}
