using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>A character saved in the database, also when the player is not on the server.</summary>
public sealed record KnownCharacter
{
    public string Key { get; init; } = "";
    public string Nickname { get; init; } = "";
    public string Guild { get; init; } = "";
    public long PlaySeconds { get; init; }
    public DateTimeOffset LastSeenAt { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
}

public sealed partial class PlayerRepository
{
    private const int MostFound = 200;

    public async Task<IReadOnlyList<KnownCharacter>> SearchAsync(string nickname)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<KnownCharacter> found = await connection.QueryAsync<KnownCharacter>(
            """
            SELECT identity_key AS Key, nickname, guild, play_seconds AS PlaySeconds, last_seen_at AS LastSeenAt, x, y, z
            FROM player
            WHERE position(lower(@nickname) in lower(nickname)) > 0 OR @nickname = ''
            ORDER BY last_seen_at DESC LIMIT @MostFound
            """,
            new { nickname, MostFound }).ConfigureAwait(false);
        return [.. found];
    }
}
