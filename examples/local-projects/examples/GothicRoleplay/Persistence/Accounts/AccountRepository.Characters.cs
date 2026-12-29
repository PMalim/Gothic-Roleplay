using Dapper;
using GothicRoleplay.Players.Looks;
using Npgsql;

namespace GothicRoleplay.Persistence.Accounts;

public sealed partial class AccountRepository
{
    private const string NameIsTaken = """
        SELECT EXISTS (SELECT 1 FROM player WHERE lower(nickname COLLATE "und-x-icu") = lower(@name COLLATE "und-x-icu"))
        """;

    public async Task<IReadOnlyList<OwnedCharacter>> CharactersAsync(long account)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        IEnumerable<CharacterRow> rows = await connection.QueryAsync<CharacterRow>(
            """
            SELECT identity_key AS Key, nickname, play_seconds AS PlaySeconds, last_seen_at AS LastSeenAt,
                is_female AS IsFemale, skin, head, face, height, build
            FROM player WHERE account_id = @account ORDER BY last_seen_at DESC, id
            """,
            new { account }).ConfigureAwait(false);
        return [.. rows.Select(row => row.ToCharacter())];
    }

    public async Task<bool> IsNameTakenAsync(string name)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<bool>(NameIsTaken, new { name }).ConfigureAwait(false);
    }

    /// <summary>False when the name is taken or the account already has all its characters.</summary>
    public async Task<bool> CreateCharacterAsync(long account, NewCharacter character, int limit)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        CharacterLook look = character.Look;
        int added = await connection.ExecuteAsync(
            $"""
            INSERT INTO player (identity_key, nickname, guild, world, x, y, z, angle, health,
                account_id, is_female, skin, head, face, height, build)
            SELECT @Key, @name, '', @World, 0, 0, 0, 0, 0, @account, @IsFemale, @Skin, @Head, @Face, @Height, @Build
            WHERE NOT ({NameIsTaken}) AND (SELECT count(*) FROM player WHERE account_id = @account) < @limit
            ON CONFLICT DO NOTHING
            """,
            new
            {
                character.Key, name = character.Name, character.World, account, limit,
                look.IsFemale, look.Skin, look.Head, look.Face, look.Height, look.Build,
            }).ConfigureAwait(false);
        return added == 1;
    }

    /// <summary>A look for a character from before accounts. Whoever has one cannot change it.</summary>
    public async Task<bool> GiveLookAsync(long account, string key, CharacterLook look)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.ExecuteAsync(
            """
            UPDATE player SET is_female = @IsFemale, skin = @Skin, head = @Head, face = @Face, height = @Height, build = @Build
            WHERE identity_key = @key AND account_id = @account AND head IS NULL
            """,
            new { key, account, look.IsFemale, look.Skin, look.Head, look.Face, look.Height, look.Build }).ConfigureAwait(false) == 1;
    }

    /// <summary>
    /// A character from before accounts goes to the account of the player who played it from the same computer and nick.
    /// </summary>
    public async Task<bool> ClaimAsync(long account, string key)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.ExecuteAsync(
            """
            UPDATE player SET account_id = @account
            WHERE identity_key = @key AND account_id IS NULL
                AND NOT EXISTS (SELECT 1 FROM player other WHERE other.account_id IS NOT NULL AND lower(other.nickname COLLATE "und-x-icu") = lower(player.nickname COLLATE "und-x-icu"))
            """,
            new { account, key }).ConfigureAwait(false) == 1;
    }

    /// <summary>
    /// Key of the character with this name; after a reload of the gamemode only the name joins a player with the save.
    /// </summary>
    public async Task<string?> KeyOfAsync(string name)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<string>(
            """
            SELECT identity_key FROM player
            WHERE account_id IS NOT NULL AND lower(nickname COLLATE "und-x-icu") = lower(@name COLLATE "und-x-icu")
            """,
            new { name }).ConfigureAwait(false);
    }

    private sealed class CharacterRow
    {
        public string Key { get; init; } = "";
        public string Nickname { get; init; } = "";
        public long PlaySeconds { get; init; }
        public DateTime LastSeenAt { get; init; }
        public bool? IsFemale { get; init; }
        public short? Skin { get; init; }
        public string? Head { get; init; }
        public short? Face { get; init; }
        public short? Height { get; init; }
        public short? Build { get; init; }

        public OwnedCharacter ToCharacter() => new(
            Key,
            Nickname,
            PlaySeconds,
            new DateTimeOffset(DateTime.SpecifyKind(LastSeenAt, DateTimeKind.Utc)),
            PlayerRepository.ReadLook(IsFemale, Skin, Head, Face, Height, Build));
    }
}
