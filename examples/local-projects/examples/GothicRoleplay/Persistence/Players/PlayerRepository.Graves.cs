using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>An NPC killed for good and who killed it (the identity key of the player).</summary>
public sealed record NpcDeath(string NpcKey, string Name, string Community, string KilledBy);

public sealed partial class PlayerRepository
{
    public async Task<IReadOnlyList<string>> LoadDeathsAsync()
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<string> keys = await connection.QueryAsync<string>("SELECT npc_key FROM npc_death").ConfigureAwait(false);
        return [.. keys];
    }

    public async Task SaveDeathAsync(NpcDeath death)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO npc_death (npc_key, name, community, killed_by) VALUES (@NpcKey, @Name, @Community, @KilledBy)
            ON CONFLICT (npc_key) DO NOTHING
            """,
            death).ConfigureAwait(false);
    }

    public async Task DeleteDeathsAsync(IReadOnlyCollection<string> keys)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            "DELETE FROM npc_death WHERE npc_key = ANY(@keys)",
            new { keys = keys.ToArray() }).ConfigureAwait(false);
    }
}
