using Dapper;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Looks;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>Inventory, equipped items and look of a player.</summary>
public sealed partial class PlayerRepository
{
    private sealed class ItemRow
    {
        public string Item { get; init; } = "";
        public int Amount { get; init; }
    }

    private sealed class GearRow
    {
        public string Slot { get; init; } = "";
        public string Item { get; init; } = "";
    }

    internal static CharacterLook? ReadLook(bool? isFemale, short? skin, string? head, short? face, short? height, short? build) =>
        head is null ? null : new CharacterLook(isFemale ?? false, skin ?? 0, head, face ?? 0, height ?? 100, build ?? 0);

    private static async Task<PlayerInventory> LoadInventoryAsync(NpgsqlConnection connection, long id)
    {
        IEnumerable<ItemRow> items = await connection.QueryAsync<ItemRow>(
            "SELECT item, amount FROM player_item WHERE player_id = @id",
            new { id }).ConfigureAwait(false);
        IEnumerable<GearRow> gear = await connection.QueryAsync<GearRow>(
            "SELECT slot, item FROM player_gear WHERE player_id = @id",
            new { id }).ConfigureAwait(false);
        return new PlayerInventory(
            items.ToDictionary(row => row.Item, row => row.Amount, StringComparer.OrdinalIgnoreCase),
            gear.ToDictionary(row => row.Slot, row => row.Item));
    }

    private static async Task ReplaceInventoryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        PlayerInventory inventory)
    {
        await connection.ExecuteAsync(
            """
            UPDATE player SET has_inventory = true WHERE id = @id;
            DELETE FROM player_item WHERE player_id = @id;
            DELETE FROM player_gear WHERE player_id = @id;
            """,
            new { id },
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_item (player_id, item, amount) VALUES (@id, @Item, @Amount)",
            inventory.Items.Where(item => item.Value > 0).Select(item => new { id, Item = item.Key, Amount = item.Value }),
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_gear (player_id, slot, item) VALUES (@id, @Slot, @Item)",
            inventory.Gear.Select(gear => new { id, Slot = gear.Key, Item = gear.Value }),
            transaction).ConfigureAwait(false);
    }
}
