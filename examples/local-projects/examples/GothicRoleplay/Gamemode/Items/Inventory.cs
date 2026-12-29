using GothicOnline.Network;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private const float DropDistance = 90;

    private static readonly PacketLimits DropLimits = new(maximumBytes: 128, messagesPerSecond: 10);

    private readonly Dictionary<PlayerId, ItemLedger> ledgers = [];
    private readonly HashSet<PlayerId> untracked = [];

    private void StartInventory()
    {
        server.Network.On<InventoryDropMessage>(DropItem, DropLimits);

        server.Events.Shot.Subscribe(e => Spend(e.Character, e.Munition));
        server.Events.SpellCast.Subscribe(e => Spend(e.Character, IsScroll(e.Spell) ? e.Spell : null));

        server.Events.PlayerDisconnected.Subscribe(e =>
        {
            ledgers.Remove(e.Player.Id);
            untracked.Remove(e.Player.Id);
        });

        if (server.IsHotReload)
        {
            foreach (Player player in server.Players)
            {
                untracked.Add(player.Id);
            }
        }
    }

    /// <summary>The game itself takes arrows and scrolls, so here they only disappear from the save.</summary>
    private void Spend(Character character, ItemInstance? item)
    {
        if (item is { } spent && character is Player player && ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            using var _ = causes.Begin("shot");
            ledger.TryTake(spent.Value, 1);
        }
    }

    private static bool IsScroll(ItemInstance? spell) =>
        spell?.Value.StartsWith("ITSC_", StringComparison.OrdinalIgnoreCase) ?? false;

    private void DropItem(Player player, InventoryDropMessage message)
    {
        using var _ = causes.Begin("drop");
        if (!player.IsSpawned || player.IsDead || message.Amount <= 0 || !TryTake(player, message))
        {
            return;
        }

        var item = new ItemInstance(message.Item);
        Position here = player.Position;
        double angle = player.Angle.Degrees * Math.PI / 180;
        var ground = new Position(
            here.X + (float)Math.Sin(angle) * DropDistance,
            here.Y,
            here.Z + (float)Math.Cos(angle) * DropDistance);

        player.Inventory.Remove(item, message.Amount);
        GroundItem dropped = server.GroundItems.Create(
            item,
            ground,
            player.World,
            message.Amount,
            player.VirtualWorld,
            physicsEnabled: true);
        RememberOrigin(dropped, "player", player.Name);
    }

    private bool TryTake(Player player, InventoryDropMessage message)
    {
        if (untracked.Contains(player.Id))
        {
            return true;
        }

        return ledgers.TryGetValue(player.Id, out ItemLedger? ledger)
            && ledger.TryTake(message.Item, message.Amount);
    }
}
