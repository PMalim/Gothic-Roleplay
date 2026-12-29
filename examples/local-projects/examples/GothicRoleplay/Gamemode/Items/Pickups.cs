using GothicRoleplay.Players.Diary;

namespace GothicRoleplay;

/// <summary>
/// Picking up from the ground. One place decides, because a refusal does not stop the other receivers of the event.
/// </summary>
public sealed partial class Gamemode
{
    private void StartPickups() => server.Events.ItemTaken.Subscribe(e =>
    {
        var player = e.Character as Player;
        DiaryCause origin = OriginOf(e.Item.Id);
        bool isHarvest = IsFromField(e.Item.Id);
        if (player is not null && isHarvest && !TrySpendStamina(player, StaminaRules.Gather * PerksOf(player).GatherCost))
        {
            e.Cancel();
            Notify(player, TooTired);
            return;
        }

        origins.Remove(e.Item.Id);
        if (isHarvest && Harvest(e.Item.Id) is { } field && player is not null)
        {
            WatchHarvest(player, field);
        }

        if (player is not null)
        {
            using var _ = causes.Begin(origin);
            if (ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
            {
                ledger.Add(e.Item.Instance.Value, e.Item.Amount);
            }

            ItemTaken(player, e.Item.Instance.Value);
        }
    });
}
