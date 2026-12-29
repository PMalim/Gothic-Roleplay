using GothicRoleplay.Accounts;
using GothicRoleplay.Persistence.Accounts;

namespace GothicRoleplay;

/// <summary>
/// "Remember me": the game keeps a random token instead of the password and signs in with it. Logging out and a new
/// password make it worthless.
/// </summary>
public sealed partial class Gamemode
{
    private static string ForgottenLogin => Tr("The remembered login is no longer valid. Enter the password.");

    private async Task<string?> LogInWithToken(Player player, LobbySession session, string login, string token)
    {
        Account? account = await store!.Ask(accounts => accounts.FindByTokenAsync(login, Secrets.HashToken(token)));
        if (account is not null)
        {
            return await OpenAccount(player, session, account, "");
        }

        if (IsWaiting(player, session))
        {
            server.Network.Send(player, new AccountTokenMessage(""));
        }

        return Miss(player, login, ForgottenLogin);
    }

    /// <summary>A new token, or an empty text when the player did not ask to be remembered.</summary>
    private async Task<string> NewToken(LobbySession session, Account account)
    {
        if (!session.Remembers)
        {
            return "";
        }

        string token = Secrets.NewToken();
        await store!.Ask(accounts => accounts.AddTokenAsync(account.Id, Secrets.HashToken(token)));
        return token;
    }

    private void ForgetToken(string token)
    {
        if (store is null || !Secrets.IsToken(token))
        {
            return;
        }

        server.Run(async () =>
        {
            try
            {
                await store.Ask(accounts => accounts.RemoveTokenAsync(Secrets.HashToken(token)));
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                server.Log($"Database: a remembered login was not removed: {error.Message}");
            }
        });
    }
}
