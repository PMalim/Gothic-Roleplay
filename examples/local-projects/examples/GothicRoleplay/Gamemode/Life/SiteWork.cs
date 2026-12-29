using GothicRoleplay.Items;
using GothicRoleplay.Life;

namespace GothicRoleplay;

/// <summary>Work at a place: sawing wood, breaking rocks, digging ore. It goes on until the player moves or gets tired.</summary>
public sealed partial class Gamemode
{
    private readonly Dictionary<string, JobStock> siteStocks = new(StringComparer.OrdinalIgnoreCase);

    private JobStock StockAt(string place)
    {
        if (!siteStocks.TryGetValue(place, out JobStock? stock))
        {
            siteStocks[place] = stock = new JobStock();
        }

        return stock;
    }

    /// <param name="place">"job:number of the point".</param>
    private JobSite? SiteOf(string place, out Position at)
    {
        at = default;
        int colon = place.LastIndexOf(':');
        if (colon <= 0
            || !LifeBook.Jobs.TryGetValue(place[..colon], out JobSite? site)
            || !int.TryParse(place[(colon + 1)..], out int index)
            || index < 0
            || index >= site.Points.Count)
        {
            return null;
        }

        float[] point = site.Points[index];
        at = new Position(point[0], point[1], point[2]);
        return site;
    }

    private void UseSite(Player player, PlayerSheet sheet, string place)
    {
        if (SiteOf(place, out Position at) is not { } site || !IsAt(player, at, site.Reach))
        {
            return;
        }

        TimeSpan now = server.Clock.Elapsed;
        if (ObstacleAt(player, site, place, now) is { } obstacle)
        {
            Notify(player, obstacle);
            return;
        }

        player.SetAngle(new Angle((float)(Math.Atan2(at.X - player.Position.X, at.Z - player.Position.Z) * 180 / Math.PI)), false);
        var definition = new ItemDefinition { Animation = site.Animation, Reusable = true, Seconds = LongestWork };
        var use = new ItemUse(site.Tool.ToUpperInvariant(), definition, director.Content.Items.Animations[site.Animation], now)
        {
            Site = new FieldJob(place),
        };
        sheet.Use = use;
        sheet.UsedAt = player.Position;
        ShowUse(player, use, isUsing: true);
        PlayUse(player, use, now);
    }

    private string? ObstacleAt(Player player, JobSite site, string place, TimeSpan now)
    {
        if (player.WeaponMode != WeaponMode.None)
        {
            return Tr("Put your weapon away first.");
        }

        if (site.Tool.Length > 0 && !HasItem(player, site.Tool))
        {
            return Tr($"You need a tool: {TitleOf(site.Tool)}.");
        }

        if (StockAt(place).Left(site, now) < 1)
        {
            return Tr("There is nothing left to do here. Come back later.");
        }

        return HasStamina(player, site.Stamina * PerksOf(player).WorkCost) ? null : TooTired;
    }

    private void UpdateSite(Player player, ItemUse use, TimeSpan now)
    {
        if (use.Site is not { } job || use.IsAbandoned || now < use.WorkFrom)
        {
            return;
        }

        if (SiteOf(job.Field, out _) is not { } site)
        {
            EndSite(player, use);
            use.Abandon(now);
            return;
        }

        bool isStarting = job.RoundEndsAt is null;
        if (!job.Advance(now, TimeSpan.FromSeconds(site.Seconds)))
        {
            if (isStarting)
            {
                ShowSite(player, site, job, now);
            }

            return;
        }

        if (StockAt(job.Field).Left(site, now) >= 1 && TrySpendStamina(player, site.Stamina * PerksOf(player).WorkCost))
        {
            using var _ = causes.Begin("job", job.Field[..job.Field.LastIndexOf(':')]);
            StockAt(job.Field).TryUse(site, now);
            GiveLoot(player, site.Loot);
            PayRound(player, site.Pay);
        }

        if (ObstacleAt(player, site, job.Field, now) is { } obstacle)
        {
            Notify(player, obstacle);
            EndSite(player, use);
            use.Abandon(now);
            return;
        }

        ShowSite(player, site, job, now);
    }

    private void ShowSite(Player player, JobSite site, FieldJob job, TimeSpan now)
    {
        int left = StockAt(job.Field).Left(site, now);
        server.Network.Send(player, new CraftProgressMessage(site.Title, Math.Max(1, site.Rounds - left + 1), site.Rounds, (int)(site.Seconds * 1000)));
    }

    private void EndSite(Player player, ItemUse use)
    {
        if (use.Site is not null)
        {
            server.Network.Send(player, new CraftProgressMessage("", 0, 0, 0));
        }
    }

    private void GiveLoot(Player player, IEnumerable<LootItem> loot)
    {
        foreach (LootItem item in LootFor(player, loot))
        {
            GiveItem(player, item.Item, item.Amount);
            Notify(player, Tr($"You get: {TitleOf(item.Item)} x{item.Amount}"));
        }
    }

    private LootItem[] LootFor(Player player, IEnumerable<LootItem> loot)
    {
        bool Knows(string fact) => TryCharacter(player, out var character) && character.Memory.Recall(fact) != 0;
        return [.. loot.Where(item => item.Falls(Knows, Random.Shared.NextDouble()))];
    }
}
