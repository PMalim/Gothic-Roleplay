using GothicRoleplay.Items;

namespace GothicRoleplay;

/// <summary>Orders at a station: the check, the work and finished pieces.</summary>
public sealed partial class Gamemode
{
    private void Craft(Player player, CraftRequestMessage request)
    {
        ItemBook book = director.Content.Items;
        if (!CanWork(player, out PlayerSheet? sheet)
            || sheet.Use is not null
            || !book.Recipes.TryGetValue(request.Recipe, out RecipeDefinition? recipe)
            || request.Amount is < 1 or > CraftLimit)
        {
            return;
        }

        StationDefinition station = book.Stations[recipe.Station];
        if (ObstacleToCraft(player, request, recipe, station) is { } obstacle)
        {
            Notify(player, obstacle);
            return;
        }

        TimeSpan now = server.Clock.Elapsed;
        var order = new CraftOrder(recipe.Station, recipe, request.Amount, request.Recipe);
        ItemAnimation animation = book.Animations[station.Animation];
        var work = new ItemDefinition { Animation = station.Animation, Seconds = order.Seconds };
        var use = new ItemUse(
            station.Tool?.ToUpperInvariant() ?? recipe.Item.ToUpperInvariant(),
            work,
            request.IsPosed ? animation.Posed() : station.Tool is null ? animation with { Hand = ItemHand.None } : animation,
            now)
        {
            Order = order,
        };

        sheet.Use = use;
        sheet.UsedAt = player.Position;
        ShowUse(player, use, isUsing: true);
        PlayUse(player, use, now);
        SendProgress(player, use, now);
    }

    private string? ObstacleToCraft(Player player, CraftRequestMessage request, RecipeDefinition recipe, StationDefinition station)
    {
        if (!RecipesOf(player).Contains(request.Recipe))
        {
            return Tr("You do not know this recipe.");
        }

        if (!IsAtStation(player, recipe.Station))
        {
            return Tr($"Stand at the station: {station.Name}.");
        }

        if (player.WeaponMode != WeaponMode.None)
        {
            return Tr("Put your weapon away first.");
        }

        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            return Tr("The server does not know your inventory. Join the game again.");
        }

        return MissingAttribute(player, recipe.Requires)
            ?? (!ledger.Has(recipe.Needs, request.Amount) ? Tr("Ingredients are missing.") : null)
            ?? (HasStamina(player, EffortOf(player, recipe)) ? null : TooTired);
    }

    private static string? MissingAttribute(Player player, Dictionary<PlayerAttribute, int> requires)
    {
        foreach ((PlayerAttribute attribute, int needed) in requires)
        {
            if (ReadAttribute(player, attribute) < needed)
            {
                return Tr($"Required: {PlayerAttributes.NameOf(attribute)} {needed}.");
            }
        }

        return null;
    }

    /// <summary>Hands over the pieces whose time has passed.</summary>
    private void UpdateOrder(Player player, ItemUse use, TimeSpan now)
    {
        if (use.Order is not { } order || use.IsAbandoned)
        {
            return;
        }

        int due = order.DueAfter(now - use.WorkFrom);
        bool isChanged = order.Made < due;
        while (order.Made < due)
        {
            if (MakeOne(player, order.Recipe) is { } obstacle)
            {
                Notify(player, obstacle);
                use.Abandon(now);
                return;
            }

            order.Made++;
            Crafted(player, order.RecipeId, order.Recipe.Amount);
        }

        if (isChanged && order.Made < order.Amount)
        {
            SendProgress(player, use, now);
        }
    }

    /// <returns>Why it failed; null: done.</returns>
    private string? MakeOne(Player player, RecipeDefinition recipe)
    {
        using var _ = causes.Begin("craft", recipe.Item);
        double effort = EffortOf(player, recipe);
        if (!HasStamina(player, effort))
        {
            return TooTired;
        }

        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger) || !ledger.TryTakeAll(recipe.Needs))
        {
            return Tr("You ran out of ingredients.");
        }

        TrySpendStamina(player, effort);

        foreach ((string item, int amount) in recipe.Needs)
        {
            player.Inventory.Remove(new ItemInstance(item), amount);
        }

        GiveItem(player, recipe.Item, recipe.Amount);
        Earn(player, LifeBook.Rules.Levels.Craft, isTold: false);
        Notify(player, Tr($"Done: {recipe.Name}{(recipe.Amount > 1 ? $" × {recipe.Amount}" : "")}"));
        return null;
    }

    private void SendProgress(Player player, ItemUse use, TimeSpan now)
    {
        CraftOrder order = use.Order!;
        TimeSpan ready = use.WorkFrom + TimeSpan.FromSeconds(order.Recipe.Seconds * (order.Made + 1)) - now;
        server.Network.Send(player, new CraftProgressMessage(
            order.Recipe.Name,
            order.Made + 1,
            order.Amount,
            (int)Math.Max(1, ready.TotalMilliseconds)));
    }

    private void EndOrder(Player player, ItemUse use, bool showsStation)
    {
        if (use.Order is not { } order)
        {
            return;
        }

        server.Network.Send(player, new CraftProgressMessage("", 0, 0, 0));
        if (showsStation && director.Content.Items.Stations.ContainsKey(order.Station))
        {
            SendCraft(player, order.Station);
        }
    }
}
