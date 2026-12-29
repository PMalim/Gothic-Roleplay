using Dapper;
using GothicRoleplay.Players.Diary;
using Npgsql;

namespace GothicRoleplay.Persistence;

/// <summary>An entry read back from the database.</summary>
public sealed record SavedDiaryEntry
{
    public long Id { get; init; }
    public DateTimeOffset At { get; init; }
    public string Kind { get; init; } = "";
    public string Subject { get; init; } = "";
    public int Change { get; init; }
    public int Result { get; init; }
    public string Source { get; init; } = "";
    public string Detail { get; init; } = "";
}

/// <summary>How many pieces of an item one cause has given or taken in all.</summary>
public sealed record ItemOrigin
{
    public string Item { get; init; } = "";
    public string Source { get; init; } = "";
    public string Detail { get; init; } = "";
    public int Gained { get; init; }
    public int Lost { get; init; }
    public DateTimeOffset LastAt { get; init; }
}

/// <summary>Which part of a diary to read. Empty kinds: all; before: older than this id, 0 for the newest.</summary>
public sealed record DiaryQuery(string Key, IReadOnlyList<string> Kinds, string Subject, long Before);

/// <summary>The diary of a character.</summary>
public sealed partial class PlayerRepository
{
    public const int DiaryPage = 100;

    public async Task<IReadOnlyList<SavedDiaryEntry>> ReadDiaryAsync(DiaryQuery query)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<SavedDiaryEntry> entries = await connection.QueryAsync<SavedDiaryEntry>(
            """
            SELECT e.id, e.at, e.kind, e.subject, e.change, e.result, e.source, e.detail
            FROM player_event e JOIN player p ON p.id = e.player_id
            WHERE p.identity_key = @Key
                AND (@Before = 0 OR e.id < @Before)
                AND (cardinality(@Kinds) = 0 OR e.kind = ANY(@Kinds))
                AND (@Subject = '' OR e.subject = @Subject)
            ORDER BY e.id DESC LIMIT @DiaryPage
            """,
            new { query.Key, query.Before, Kinds = query.Kinds.ToArray(), query.Subject, DiaryPage }).ConfigureAwait(false);
        return [.. entries];
    }

    public async Task<IReadOnlyList<ItemOrigin>> ReadItemOriginsAsync(string key)
    {
        await using NpgsqlConnection connection = await OpenAsync().ConfigureAwait(false);
        IEnumerable<ItemOrigin> origins = await connection.QueryAsync<ItemOrigin>(
            """
            SELECT e.subject AS Item, e.source, e.detail,
                coalesce(sum(e.change) FILTER (WHERE e.change > 0), 0)::integer AS Gained,
                coalesce(-sum(e.change) FILTER (WHERE e.change < 0), 0)::integer AS Lost,
                max(e.at) AS LastAt
            FROM player_event e JOIN player p ON p.id = e.player_id
            WHERE p.identity_key = @key AND e.kind = 'item'
            GROUP BY e.subject, e.source, e.detail
            ORDER BY max(e.id) DESC
            """,
            new { key }).ConfigureAwait(false);
        return [.. origins];
    }

    private static Task AddDiaryAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, long id, IReadOnlyList<DiaryEntry> diary) =>
        connection.ExecuteAsync(
            """
            INSERT INTO player_event (player_id, at, kind, subject, change, result, source, detail)
            VALUES (@id, @At, @Kind, @Subject, @Change, @Result, @Source, @Detail)
            """,
            diary.Select(entry => new { id, At = entry.At.UtcDateTime, entry.Kind, entry.Subject, entry.Change, entry.Result, entry.Source, entry.Detail }),
            transaction);
}
