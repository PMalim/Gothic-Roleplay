using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence.Accounts;

/// <summary>Tokens of remembered logins. One that has not been used for <see cref="TokenDays"/> days is no longer valid.</summary>
public sealed partial class AccountRepository
{
    public const int TokenDays = 90;

    public async Task<bool> AddTokenAsync(long account, string tokenHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        await connection.ExecuteAsync(
            "DELETE FROM account_token WHERE used_at < now() - make_interval(days => @days)",
            new { days = TokenDays }).ConfigureAwait(false);
        return await connection.ExecuteAsync(
            "INSERT INTO account_token (token_hash, account_id) VALUES (@tokenHash, @account)",
            new { tokenHash, account }).ConfigureAwait(false) == 1;
    }

    /// <summary>The account of a valid token, which stays valid for the next <see cref="TokenDays"/> days.</summary>
    public async Task<Account?> FindByTokenAsync(string login, string tokenHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<Account>(
            """
            UPDATE account_token SET used_at = now()
            FROM account
            WHERE token_hash = @tokenHash AND account.id = account_id AND lower(login) = lower(@login)
                AND used_at >= now() - make_interval(days => @days)
            RETURNING account.id, login, password_hash AS PasswordHash, recovery_hash AS RecoveryHash
            """,
            new { login, tokenHash, days = TokenDays }).ConfigureAwait(false);
    }

    public async Task<bool> RemoveTokenAsync(string tokenHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.ExecuteAsync("DELETE FROM account_token WHERE token_hash = @tokenHash", new { tokenHash }).ConfigureAwait(false) == 1;
    }
}
