using Dapper;
using GothicRoleplay.Life;
using Npgsql;

namespace GothicRoleplay.Persistence.Life;

/// <summary>SQL of chests, notices and letters. Brotherhoods, houses and stalls have their own files.</summary>
public sealed partial class LifeRepository(PlayerRepository players)
{
    public async Task<SavedLife> LoadAsync()
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        IEnumerable<(string, string, int)> chests = await connection.QueryAsync<(string, string, int)>("SELECT chest, item, amount FROM chest_item").ConfigureAwait(false);
        IEnumerable<NoticeRow> notices = await connection.QueryAsync<NoticeRow>(
            """
            SELECT id, author_key AS AuthorKey, author, title, body, reward, taker_key AS TakerKey, taker, created_at AS CreatedAt
            FROM notice ORDER BY id
            """).ConfigureAwait(false);
        IEnumerable<LetterRow> letters = await connection.QueryAsync<LetterRow>(
            "SELECT id, to_key AS ToKey, sender, body, gold, sent_at AS SentAt FROM letter ORDER BY id").ConfigureAwait(false);
        return new SavedLife(
            [.. chests],
            [.. notices.Select(row => new Notice(row.Id, row.AuthorKey, row.Author, row.Title, row.Body, row.Reward, row.TakerKey, row.Taker, row.CreatedAt))],
            [.. letters.Select(row => new Letter(row.Id, row.ToKey, row.Sender, row.Body, row.Gold, row.SentAt))],
            await LoadCompaniesAsync(connection).ConfigureAwait(false),
            await LoadLeasesAsync(connection).ConfigureAwait(false),
            await LoadPricesAsync(connection).ConfigureAwait(false));
    }

    /// <param name="amount">Zero: there is none left.</param>
    public async Task SaveChestAsync(string chest, string item, int amount)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            amount > 0
                ? """
                  INSERT INTO chest_item (chest, item, amount) VALUES (@chest, @item, @amount)
                  ON CONFLICT (chest, item) DO UPDATE SET amount = excluded.amount
                  """
                : "DELETE FROM chest_item WHERE chest = @chest AND item = @item",
            new { chest, item = item.ToUpperInvariant(), amount }).ConfigureAwait(false);
    }

    public async Task SaveNoticeAsync(Notice notice)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO notice (id, author_key, author, title, body, reward, taker_key, taker, created_at)
            VALUES (@Id, @AuthorKey, @Author, @Title, @Text, @Reward, @TakerKey, @Taker, @CreatedAt)
            ON CONFLICT (id) DO UPDATE SET taker_key = excluded.taker_key, taker = excluded.taker
            """,
            notice).ConfigureAwait(false);
    }

    public async Task DeleteNoticeAsync(long id)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("DELETE FROM notice WHERE id = @id", new { id }).ConfigureAwait(false);
    }

    public async Task SaveLetterAsync(Letter letter)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            """
            INSERT INTO letter (id, to_key, sender, body, gold, sent_at) VALUES (@Id, @ToKey, @From, @Text, @Gold, @SentAt)
            ON CONFLICT (id) DO UPDATE SET gold = excluded.gold
            """,
            letter).ConfigureAwait(false);
    }

    public async Task DeleteLetterAsync(long id)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("DELETE FROM letter WHERE id = @id", new { id }).ConfigureAwait(false);
    }

    private sealed class NoticeRow
    {
        public long Id { get; init; }
        public string AuthorKey { get; init; } = "";
        public string Author { get; init; } = "";
        public string Title { get; init; } = "";
        public string Body { get; init; } = "";
        public int Reward { get; init; }
        public string TakerKey { get; init; } = "";
        public string Taker { get; init; } = "";
        public DateTimeOffset CreatedAt { get; init; }
    }

    private sealed class LetterRow
    {
        public long Id { get; init; }
        public string ToKey { get; init; } = "";
        public string Sender { get; init; } = "";
        public string Body { get; init; } = "";
        public int Gold { get; init; }
        public DateTimeOffset SentAt { get; init; }
    }
}
