using Dapper;
using GothicRoleplay.Items;
using GothicRoleplay.Players;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>
/// SQL of <see cref="PlayerRecord"/>. Every save is one transaction, so the database never holds half a player.
/// </summary>
public sealed partial class PlayerRepository(string connectionString)
{
    private bool schemaReady;

    /// <summary>Creates missing tables; returns the names of the applied migrations.</summary>
    public async Task<IReadOnlyList<string>> PrepareAsync()
    {
        await using NpgsqlConnection connection = await ConnectAsync().ConfigureAwait(false);
        IReadOnlyList<string> applied = await MigrationRunner.ApplyAsync(connection).ConfigureAwait(false);
        schemaReady = true;
        return applied;
    }

    public async Task<PlayerRecord?> LoadAsync(string key)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        PlayerRow? row = await connection.QuerySingleOrDefaultAsync<PlayerRow>(
            """
            SELECT id, nickname, guild, world, x, y, z, angle, health, stamina, play_seconds AS PlaySeconds, description, home, calling,
                account_id AS AccountId, has_inventory AS HasInventory, is_female AS IsFemale, skin, head, face, height, build
            FROM player WHERE identity_key = @key
            """,
            new { key }).ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        var owner = new { row.Id };
        IEnumerable<PersonRow> people = await connection.QueryAsync<PersonRow>(
            "SELECT person_key AS Key, name, relation, note FROM player_person WHERE player_id = @Id",
            owner).ConfigureAwait(false);
        IEnumerable<BondRow> npcs = await connection.QueryAsync<BondRow>(
            """
            SELECT n.key, n.name, n.label, n.community, r.affinity, r.talks, r.hits, r.kills, r.last_talk_at AS LastTalkAt
            FROM player_npc_relation r JOIN npc n ON n.key = r.npc_key
            WHERE r.player_id = @Id
            """,
            owner).ConfigureAwait(false);
        IEnumerable<CommunityRow> communities = await connection.QueryAsync<CommunityRow>(
            "SELECT community, reputation FROM player_community_relation WHERE player_id = @Id",
            owner).ConfigureAwait(false);
        IEnumerable<GrudgeRow> grudges = await connection.QueryAsync<GrudgeRow>(
            "SELECT community, hours_left AS HoursLeft FROM player_grudge WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        IEnumerable<string> vendettas = await connection.QueryAsync<string>(
            "SELECT community FROM player_vendetta WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        IEnumerable<AttributeRow> attributes = await connection.QueryAsync<AttributeRow>(
            "SELECT attribute, raised FROM player_attribute WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        IEnumerable<string> recipes = await connection.QueryAsync<string>(
            "SELECT recipe FROM player_recipe WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        IEnumerable<MissionRow> missions = await connection.QueryAsync<MissionRow>(
            "SELECT mission, is_done AS IsDone FROM player_mission WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        IEnumerable<MemoryRow> memory = await connection.QueryAsync<MemoryRow>(
            "SELECT fact, value, changed_at AS ChangedAt FROM player_memory WHERE player_id = @Id",
            owner).ConfigureAwait(false);

        return new PlayerRecord
        {
            Key = key,
            Nickname = row.Nickname,
            Guild = row.Guild,
            World = row.World,
            X = row.X,
            Y = row.Y,
            Z = row.Z,
            Angle = row.Angle,
            Health = row.Health,
            Stamina = row.Stamina,
            PlaySeconds = row.PlaySeconds,
            Description = row.Description,
            Home = row.Home,
            Calling = row.Calling,
            AccountId = row.AccountId,
            Look = ReadLook(row.IsFemale, row.Skin, row.Head, row.Face, row.Height, row.Build),
            Inventory = row.HasInventory ? await LoadInventoryAsync(connection, row.Id).ConfigureAwait(false) : null,
            People = [.. people.Select(person => new KnownPerson(person.Key, person.Name, person.Relation, person.Note))],
            Npcs = [.. npcs.Select(bond => bond.ToBond())],
            Communities = communities.ToDictionary(item => item.Community, item => (int)item.Reputation),
            Vendettas = [.. vendettas],
            Recipes = [.. recipes],
            Missions = missions.ToDictionary(item => item.Mission, item => item.IsDone),
            Memory = [.. memory.Select(entry => entry.ToEntry())],
            Raised = ReadAttributes(attributes),
            GrudgeHours = grudges.ToDictionary(item => item.Community, item => item.HoursLeft),
        };
    }

    /// <summary>An attribute with a name unknown to this version is skipped.</summary>
    private static Dictionary<PlayerAttribute, int> ReadAttributes(IEnumerable<AttributeRow> rows)
    {
        var raised = new Dictionary<PlayerAttribute, int>();
        foreach (AttributeRow row in rows)
        {
            if (Enum.TryParse(row.Attribute, out PlayerAttribute attribute))
            {
                raised[attribute] = row.Raised;
            }
        }

        return raised;
    }

    internal async Task<NpgsqlConnection> OpenAsync()
    {
        if (!schemaReady)
        {
            await PrepareAsync().ConfigureAwait(false);
        }

        return await ConnectAsync().ConfigureAwait(false);
    }

    private async Task<NpgsqlConnection> ConnectAsync()
    {
        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync().ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
