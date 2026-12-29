using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>Soil of the fields.</summary>
public sealed partial class PlayerRepository
{
    public async Task<IReadOnlyDictionary<string, double>> LoadSoilsAsync()
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<(string Field, double Soil)> rows = await connection.QueryAsync<(string, double)>("SELECT field, soil FROM field_soil").ConfigureAwait(false);
        return rows.ToDictionary(row => row.Field, row => row.Soil);
    }

    public async Task SaveSoilsAsync(IReadOnlyDictionary<string, double> soils)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO field_soil (field, soil) SELECT * FROM unnest(@fields, @values)
            ON CONFLICT (field) DO UPDATE SET soil = excluded.soil
            """,
            new { fields = soils.Keys.ToArray(), values = soils.Values.ToArray() }).ConfigureAwait(false);
    }
}
