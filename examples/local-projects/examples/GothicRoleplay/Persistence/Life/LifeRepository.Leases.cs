using Dapper;
using GothicRoleplay.Life;
using Npgsql;

namespace GothicRoleplay.Persistence.Life;

/// <summary>Houses, stalls and the prices on them.</summary>
public sealed partial class LifeRepository
{
    private static async Task<IReadOnlyList<Lease>> LoadLeasesAsync(NpgsqlConnection connection) =>
    [
        .. (await connection.QueryAsync<LeaseRow>("SELECT place, owner_key AS OwnerKey, owner, until FROM lease").ConfigureAwait(false))
            .Select(row => new Lease(row.Place, row.OwnerKey, row.Owner, row.Until)),
    ];

    private static async Task<IReadOnlyList<(string Owner, string Item, int Price)>> LoadPricesAsync(NpgsqlConnection connection) =>
        [.. await connection.QueryAsync<(string, string, int)>("SELECT owner_key, item, price FROM good_price").ConfigureAwait(false)];

    public async Task SaveLeaseAsync(Lease lease)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO lease (place, owner_key, owner, until) VALUES (@Place, @OwnerKey, @Owner, @Until)
            ON CONFLICT (place) DO UPDATE SET owner_key = excluded.owner_key, owner = excluded.owner, until = excluded.until
            """,
            lease).ConfigureAwait(false);
    }

    public async Task DeleteLeaseAsync(string place)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("DELETE FROM lease WHERE place = @place", new { place }).ConfigureAwait(false);
    }

    public async Task SavePriceAsync(string owner, string item, int price)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO good_price (owner_key, item, price) VALUES (@owner, @item, @price)
            ON CONFLICT (owner_key, item) DO UPDATE SET price = excluded.price
            """,
            new { owner, item = item.ToUpperInvariant(), price }).ConfigureAwait(false);
    }

    private sealed class LeaseRow
    {
        public string Place { get; init; } = "";
        public string OwnerKey { get; init; } = "";
        public string Owner { get; init; } = "";
        public DateTimeOffset Until { get; init; }
    }
}
