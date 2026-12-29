using GothicOnline.Network;
using GothicRoleplay.Items;

namespace GothicRoleplay;

/// <summary>
/// Using items from behaviors/items.json. The client only asks: the server checks that the player has the item, runs the
/// animation, and at the end takes the piece and starts the effects.
/// </summary>
public sealed partial class Gamemode
{
    /// <summary>Whoever goes further away (cm) interrupts the activity.</summary>
    private const float UseRange = 120;

    private static readonly PacketLimits ItemUseLimits = new(maximumBytes: 128, messagesPerSecond: 6);

    private readonly Dictionary<PlayerId, PlayerSheet> sheets = [];

    private void StartItems()
    {
        server.Network.Register<ItemCatalogMessage>();
        server.Network.Register<ItemUseStateMessage>();
        server.Network.Register<FieldSoilMessage>();
        server.Network.Register<NoticeMessage>();
        server.Network.On<ItemUseMessage>((player, message) => UseItem(player, message.Item), ItemUseLimits);
        server.Network.On<ItemStopMessage>((player, _) => StopWork(player), ItemUseLimits);
        server.Events.Tick.Subscribe(e => UpdateItems(e.Elapsed, e.Delta));
        server.Events.PlayerDisconnected.Subscribe(e => sheets.Remove(e.Player.Id));
        StartBonuses();
        StartCrafting();

        if (server.IsHotReload)
        {
            foreach (Player player in server.Players)
            {
                PreparePlayer(player);
            }
        }
    }

    /// <summary>Remembers the player's attributes without extras and sends the item descriptions.</summary>
    private void PreparePlayer(Player player)
    {
        sheets[player.Id] = new PlayerSheet(PlayerAttributes.All.ToDictionary(attribute => attribute, attribute => ReadAttribute(player, attribute)));
        ApplyAttributes(player);
        SendCatalog(player);
        SendVisualsTo(player);
    }

    private void UseItem(Player player, string item)
    {
        if (!sheets.TryGetValue(player.Id, out PlayerSheet? sheet) || !player.IsSpawned || player.IsDead)
        {
            return;
        }

        TimeSpan now = server.Clock.Elapsed;
        if (sheet.Use is { } current)
        {
            // The same tool again: put it away early.
            if (current.Definition.Reusable && current.Item.Equals(item, StringComparison.OrdinalIgnoreCase) && current.Abandon(now))
            {
                PlayUse(player, current, now);
            }

            return;
        }

        ItemBook book = director.Content.Items;
        if (book.Find(item) is not { DoesSomething: true } definition || !HasItem(player, item))
        {
            return;
        }

        if (ObstacleTo(player, sheet, item, definition, now) is { } obstacle)
        {
            Notify(player, obstacle);
            return;
        }

        FieldJob? job = JobFor(player, item);
        if (job is not null && SoilOf(job.Field).IsBest)
        {
            Notify(player, Tr("The soil cannot be any better."));
            job = null;
        }

        if (job is not null && !HasStamina(player, RoundCost(player, Book.Fields[job.Field].Work!)))
        {
            Notify(player, TooTired);
            return;
        }

        var use = new ItemUse(
            item.ToUpperInvariant(),
            job is null && !IsForShow(definition) ? definition : definition with { Seconds = LongestWork },
            book.AnimationOf(definition),
            now)
        {
            Job = job,
        };
        sheet.Use = use;
        sheet.UsedAt = player.Position;
        if (use.IsDone(now))
        {
            FinishUse(player, sheet, use, now);
            return;
        }

        ShowUse(player, use, isUsing: true);
        PlayUse(player, use, now);
    }

    /// <summary>A broom or a brush: nothing happens at the end, so the player decides when it comes.</summary>
    private static bool IsForShow(ItemDefinition definition) => definition.Reusable && definition.Effects.Count == 0;

    private string? ObstacleTo(Player player, PlayerSheet sheet, string item, ItemDefinition definition, TimeSpan now)
    {
        if (!definition.WhileFighting && player.WeaponMode != WeaponMode.None)
        {
            return Tr("Put your weapon away first.");
        }

        TimeSpan wait = sheet.WaitFor(definition.CooldownKeyOf(item), now);
        if (wait > TimeSpan.Zero)
        {
            return Tr($"You can use it in {ItemText.Time(wait.TotalSeconds)}.");
        }

        return MissingAttribute(player, definition.Requires)
            ?? (TeachesNothing(player, definition) ? Tr("You already know this recipe.") : null);
    }

    private bool HasItem(Player player, string item) =>
        untracked.Contains(player.Id)
        || (ledgers.TryGetValue(player.Id, out ItemLedger? ledger) && ledger.AmountOf(item) > 0);

    private void GiveItem(Player player, string item, int amount)
    {
        player.Inventory.Give(new ItemInstance(item), amount);
        if (ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            ledger.Add(item, amount);
        }
    }

    private void Notify(Player player, string text) => server.Network.Send(player, new NoticeMessage(text));
}
