using GothicRoleplay.Items;

namespace GothicRoleplay;

/// <summary>An item being used: animation, interruption and effect.</summary>
public sealed partial class Gamemode
{
    private void UpdateItems(TimeSpan now, TimeSpan delta)
    {
        foreach (Player player in server.Players)
        {
            if (sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
            {
                UpdateUse(player, sheet, now);
                UpdateBonuses(player, sheet, now, delta);
            }
        }
    }

    private void UpdateUse(Player player, PlayerSheet sheet, TimeSpan now)
    {
        if (sheet.Use is not { } use)
        {
            return;
        }

        bool isInterrupted = !player.IsSpawned
            || player.IsDead
            || (!use.Definition.WhileFighting && player.WeaponMode != WeaponMode.None)
            || player.Position.DistanceTo(sheet.UsedAt).Centimeters > UseRange;

        if (isInterrupted)
        {
            InterruptUse(player, sheet);
            return;
        }

        UpdateOrder(player, use, now);
        UpdateJob(player, use, now);
        UpdateSite(player, use, now);
        if (use.IsDone(now))
        {
            FinishUse(player, sheet, use, now);
        }
        else
        {
            PlayUse(player, use, now);
        }
    }

    private static void PlayUse(Player player, ItemUse use, TimeSpan now)
    {
        foreach (string animation in use.Advance(now))
        {
            player.PlayAnimation(new AnimationName(animation));
        }
    }

    /// <summary>Interrupted use: the item stays, there are no effects.</summary>
    private void InterruptUse(Player player, PlayerSheet sheet)
    {
        if (sheet.Use is not { } use)
        {
            return;
        }

        sheet.Use = null;
        ShowUse(player, use, isUsing: false);
        EndOrder(player, use, showsStation: false);
        EndJob(player, use);
        EndSite(player, use);
        if (use.CurrentAnimation.Length > 0 && player.IsSpawned && !player.IsDead)
        {
            player.StopAnimation(new AnimationName(use.CurrentAnimation));
        }
    }

    private void StopWork(Player player)
    {
        if (sheets.TryGetValue(player.Id, out PlayerSheet? sheet) && sheet.Use is { IsLasting: true })
        {
            InterruptUse(player, sheet);
        }
    }

    private void FinishUse(Player player, PlayerSheet sheet, ItemUse use, TimeSpan now)
    {
        sheet.Use = null;
        ShowUse(player, use, isUsing: false);
        EndJob(player, use);
        EndSite(player, use);
        if (use.Order is not null)
        {
            EndOrder(player, use, showsStation: !use.IsAbandoned);
            return;
        }

        using var _ = causes.Begin("use", use.Item);
        if (use.IsAbandoned || !Consume(player, use))
        {
            return;
        }

        Eat(player, use.Item);
        sheet.StartCooldown(use.Definition.CooldownKeyOf(use.Item), use.Definition.Cooldown, now);
        ItemBook book = director.Content.Items;
        var user = new PlayerItemUser(this, player, sheet);
        foreach (ItemEffect effect in use.Definition.Effects)
        {
            // A reload may have removed the bonus this item started with.
            bool isKnown = effect is not BonusEffect bonus || book.Bonuses.ContainsKey(bonus.Bonus);
            if (isKnown && (effect.Chance is not { } chance || Random.Shared.NextDouble() < chance))
            {
                effect.Apply(user, use.Item, book);
            }
        }
    }

    private bool Consume(Player player, ItemUse use)
    {
        if (use.Definition.Reusable)
        {
            return HasItem(player, use.Item);
        }

        // It could have been dropped or sold in the meantime.
        if (!untracked.Contains(player.Id)
            && !(ledgers.TryGetValue(player.Id, out ItemLedger? ledger) && ledger.TryTake(use.Item, 1)))
        {
            return false;
        }

        player.Inventory.Remove(new ItemInstance(use.Item));
        return true;
    }

    private void ShowUse(Player player, ItemUse use, bool isUsing)
    {
        var message = new ItemUseStateMessage(player.Id.Value, isUsing ? use.Item : "", (byte)use.Hand, isUsing && use.IsLasting);
        foreach (Player viewer in server.Players)
        {
            server.Network.Send(viewer, message);
        }
    }
}
