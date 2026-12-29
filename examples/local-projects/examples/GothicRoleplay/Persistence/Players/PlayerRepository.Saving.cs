using Dapper;
using GothicRoleplay.Items;
using GothicRoleplay.Players;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>Saves a whole player in one transaction.</summary>
public sealed partial class PlayerRepository
{
    public async Task SaveAsync(PlayerRecord record)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);

        long id = await connection.ExecuteScalarAsync<long>(
            """
            INSERT INTO player (identity_key, nickname, guild, world, x, y, z, angle, health, stamina, play_seconds, description,
                home, calling)
            VALUES (@Key, @Nickname, @Guild, @World, @X, @Y, @Z, @Angle, @Health, @Stamina, @PlaySeconds,
                @Description, @Home, @Calling)
            ON CONFLICT (identity_key) DO UPDATE SET
                nickname = excluded.nickname, guild = excluded.guild, world = excluded.world,
                x = excluded.x, y = excluded.y, z = excluded.z, angle = excluded.angle,
                health = excluded.health, stamina = excluded.stamina, play_seconds = excluded.play_seconds,
                description = excluded.description, home = excluded.home, calling = excluded.calling,
                last_seen_at = CASE WHEN @IsAway THEN player.last_seen_at ELSE now() END
            RETURNING id
            """,
            record,
            transaction).ConfigureAwait(false);

        await ReplacePeopleAsync(connection, transaction, id, record.People).ConfigureAwait(false);
        await ReplaceNpcsAsync(connection, transaction, id, record.Npcs).ConfigureAwait(false);
        await ReplaceCommunitiesAsync(connection, transaction, id, record).ConfigureAwait(false);
        await ReplaceAttributesAsync(connection, transaction, id, record.Raised).ConfigureAwait(false);
        await ReplaceRecipesAsync(connection, transaction, id, record.Recipes).ConfigureAwait(false);
        await ReplaceMissionsAsync(connection, transaction, id, record.Missions).ConfigureAwait(false);
        await ReplaceMemoryAsync(connection, transaction, id, record.Memory).ConfigureAwait(false);
        await AddDiaryAsync(connection, transaction, id, record.Diary).ConfigureAwait(false);
        if (record.Inventory is { } inventory)
        {
            await ReplaceInventoryAsync(connection, transaction, id, inventory).ConfigureAwait(false);
        }

        await transaction.CommitAsync().ConfigureAwait(false);
    }

    private static async Task ReplacePeopleAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyList<KnownPerson> people)
    {
        await connection.ExecuteAsync("DELETE FROM player_person WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO player_person (player_id, person_key, name, relation, note)
            VALUES (@id, @Key, @Name, @Relation, @Note)
            """,
            people.Select(person => new { id, person.Key, person.Name, person.Relation, person.Note }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceNpcsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyList<NpcBond> npcs)
    {
        // Always in the same order, so two transactions cannot wait for each other.
        NpcBond[] ordered = [.. npcs.OrderBy(bond => bond.Key, StringComparer.Ordinal)];

        await connection.ExecuteAsync(
            """
            INSERT INTO npc (key, name, label, community) VALUES (@Key, @Name, @Label, @Community)
            ON CONFLICT (key) DO UPDATE SET
                name = excluded.name, label = excluded.label, community = excluded.community
            """,
            ordered.Select(bond => new { bond.Key, bond.Name, bond.Label, bond.Community }),
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync("DELETE FROM player_npc_relation WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO player_npc_relation (player_id, npc_key, affinity, talks, hits, kills, last_talk_at)
            VALUES (@id, @Key, @Affinity, @Talks, @Hits, @Kills, @LastTalkAt)
            """,
            ordered.Select(bond => new
            {
                id,
                bond.Key,
                bond.Affinity,
                bond.Talks,
                bond.Hits,
                bond.Kills,
                LastTalkAt = bond.LastTalkAt?.UtcDateTime,
            }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceCommunitiesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        PlayerRecord record)
    {
        await connection.ExecuteAsync(
            """
            DELETE FROM player_community_relation WHERE player_id = @id;
            DELETE FROM player_grudge WHERE player_id = @id;
            DELETE FROM player_vendetta WHERE player_id = @id;
            """,
            new { id },
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO player_community_relation (player_id, community, reputation)
            VALUES (@id, @Community, @Reputation)
            """,
            record.Communities.Select(item => new { id, Community = item.Key, Reputation = item.Value }),
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_grudge (player_id, community, hours_left) VALUES (@id, @Community, @Hours)",
            record.GrudgeHours.Select(item => new { id, Community = item.Key, Hours = item.Value }),
            transaction).ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_vendetta (player_id, community) VALUES (@id, @community)",
            record.Vendettas.Select(community => new { id, community }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceAttributesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyDictionary<PlayerAttribute, int> raised)
    {
        await connection.ExecuteAsync("DELETE FROM player_attribute WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_attribute (player_id, attribute, raised) VALUES (@id, @Attribute, @Raised)",
            raised.Select(item => new { id, Attribute = item.Key.ToString(), Raised = item.Value }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceRecipesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyList<string> recipes)
    {
        await connection.ExecuteAsync("DELETE FROM player_recipe WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_recipe (player_id, recipe) VALUES (@id, @recipe)",
            recipes.Select(recipe => new { id, recipe }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceMissionsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyDictionary<string, bool> missions)
    {
        await connection.ExecuteAsync("DELETE FROM player_mission WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_mission (player_id, mission, is_done) VALUES (@id, @Mission, @IsDone)",
            missions.Select(item => new { id, Mission = item.Key, IsDone = item.Value }),
            transaction).ConfigureAwait(false);
    }

    private static async Task ReplaceMemoryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long id,
        IReadOnlyList<MemoryEntry> memory)
    {
        await connection.ExecuteAsync("DELETE FROM player_memory WHERE player_id = @id", new { id }, transaction)
            .ConfigureAwait(false);
        await connection.ExecuteAsync(
            "INSERT INTO player_memory (player_id, fact, value, changed_at) VALUES (@id, @Fact, @Value, @ChangedAt)",
            memory.Select(entry => new { id, entry.Fact, entry.Value, ChangedAt = entry.ChangedAt.UtcDateTime }),
            transaction).ConfigureAwait(false);
    }
}
