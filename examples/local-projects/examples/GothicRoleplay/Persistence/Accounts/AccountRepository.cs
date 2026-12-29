using Dapper;
using Npgsql;

namespace GothicRoleplay.Persistence.Accounts;

/// <summary>SQL of accounts. Characters of an account: <c>AccountRepository.Characters.cs</c>.</summary>
public sealed partial class AccountRepository(PlayerRepository players)
{
    public async Task<Account?> FindAsync(string login)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<Account>(
            """
            SELECT id, login, password_hash AS PasswordHash, recovery_hash AS RecoveryHash
            FROM account WHERE lower(login) = lower(@login)
            """,
            new { login }).ConfigureAwait(false);
    }

    /// <summary>Null when the login is taken.</summary>
    public async Task<Account?> CreateAsync(string login, string passwordHash, string recoveryHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<Account>(
            """
            INSERT INTO account (login, password_hash, recovery_hash) VALUES (@login, @passwordHash, @recoveryHash)
            ON CONFLICT DO NOTHING
            RETURNING id, login, password_hash AS PasswordHash, recovery_hash AS RecoveryHash
            """,
            new { login, passwordHash, recoveryHash }).ConfigureAwait(false);
    }

    /// <summary>
    /// A new password and a new code; remembered logins stop working. The old code has to match the one in the database, so it works only once.
    /// </summary>
    public async Task<bool> RecoverAsync(Account account, string passwordHash, string recoveryHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        long changed = await connection.ExecuteScalarAsync<long>(
            """
            WITH changed AS (
                UPDATE account SET password_hash = @passwordHash, recovery_hash = @newRecovery
                WHERE id = @Id AND recovery_hash = @usedRecovery
                RETURNING id
            ), forgotten AS (
                DELETE FROM account_token WHERE account_id IN (SELECT id FROM changed)
            )
            SELECT count(*) FROM changed
            """,
            new { account.Id, passwordHash, newRecovery = recoveryHash, usedRecovery = account.RecoveryHash }).ConfigureAwait(false);
        return changed == 1;
    }

    public async Task<bool> MarkLoginAsync(long id)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.ExecuteAsync("UPDATE account SET last_login_at = now() WHERE id = @id", new { id }).ConfigureAwait(false) == 1;
    }

    /// <summary>
    /// A code from an administrator for the owner of a character. Returns the login, or null when the character has no
    /// account.
    /// </summary>
    public async Task<string?> ReplaceCodeAsync(string characterKey, string recoveryHash)
    {
        await using NpgsqlConnection connection = await players.OpenAsync().ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<string>(
            """
            UPDATE account SET recovery_hash = @recoveryHash
            WHERE id = (SELECT account_id FROM player WHERE identity_key = @characterKey)
            RETURNING login
            """,
            new { characterKey, recoveryHash }).ConfigureAwait(false);
    }
}
