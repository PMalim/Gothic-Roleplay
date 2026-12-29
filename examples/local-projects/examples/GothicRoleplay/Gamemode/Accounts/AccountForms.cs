using GothicRoleplay.Accounts;
using GothicRoleplay.Persistence.Accounts;

namespace GothicRoleplay;

/// <summary>Signing in, registration and a new password with a recovery code.</summary>
public sealed partial class Gamemode
{
    private static string WrongLogin => Tr("Wrong user name or password.");
    private static string WrongCode => Tr("Wrong user name or recovery code.");

    private readonly AttemptLimit wrongPasswords = new(5, TimeSpan.FromMinutes(1));
    private readonly AttemptLimit wrongAddresses = new(20, TimeSpan.FromMinutes(10));
    private readonly AttemptLimit registrations = new(5, TimeSpan.FromHours(1));

    private void ReceiveAccount(Player player, AccountMessage message)
    {
        if (!TryLobby(player, out LobbySession? session) || session.Account is not null)
        {
            return;
        }

        var kind = (AccountRequest)message.Kind;
        string login = message.Login.Trim();
        string? problem = AccountRules.ProblemWith(login, message.Proof) ?? WaitOf(player, login, kind);
        if (problem is not null)
        {
            RefuseAccount(player, problem);
            return;
        }

        session.Remembers = message.Remember && kind != AccountRequest.Token;
        Work(player, session, text => RefuseAccount(player, text), () => kind switch
        {
            AccountRequest.Login => LogIn(player, session, login, message.Proof),
            AccountRequest.Register => Register(player, session, login, message.Proof),
            AccountRequest.Recover => Recover(player, session, login, message.Proof, message.Code),
            AccountRequest.Token => LogInWithToken(player, session, login, message.Proof),
            _ => Task.FromResult<string?>(Tr("Unknown form.")),
        });
    }

    private void RefuseAccount(Player player, string problem) => server.Network.Send(player, new AccountReplyMessage(problem, ""));

    private string? WaitOf(Player player, string login, AccountRequest kind)
    {
        TimeSpan now = server.Clock.Elapsed;
        TimeSpan wait = kind == AccountRequest.Register
            ? registrations.WaitFor(player.IpAddress, now)
            : TimeSpan.FromTicks(Math.Max(wrongPasswords.WaitFor(PairOf(player, login), now).Ticks, wrongAddresses.WaitFor(player.IpAddress, now).Ticks));
        return wait > TimeSpan.Zero ? Tr($"Too many attempts. Try again in {Math.Ceiling(wait.TotalMinutes):0} min.") : null;
    }

    private static string PairOf(Player player, string login) => player.IpAddress + "\n" + login;

    private string Miss(Player player, string login, string text)
    {
        if (player.IsValid)
        {
            wrongPasswords.Add(PairOf(player, login), server.Clock.Elapsed);
            wrongAddresses.Add(player.IpAddress, server.Clock.Elapsed);
        }

        return text;
    }

    private async Task<string?> LogIn(Player player, LobbySession session, string login, string proof)
    {
        Account? account = await store!.Ask(accounts => accounts.FindAsync(login));
        bool matches = await Task.Run(() => Secrets.Matches(proof, account?.PasswordHash ?? Secrets.Nobody));
        if (account is null || !matches)
        {
            return Miss(player, login, WrongLogin);
        }

        return await OpenAccount(player, session, account, "");
    }

    private async Task<string?> Register(Player player, LobbySession session, string login, string proof)
    {
        string code = Secrets.NewCode();
        (string password, string recovery) = await Task.Run(() => (Secrets.Hash(proof), Secrets.Hash(Secrets.PlainCode(code))));
        Account? account = await store!.Ask(accounts => accounts.CreateAsync(login, password, recovery));
        if (account is null)
        {
            return Tr("This user name is taken.");
        }

        if (player.IsValid)
        {
            registrations.Add(player.IpAddress, server.Clock.Elapsed);
        }

        server.Log($"Account: new '{login}'.");
        return await OpenAccount(player, session, account, code);
    }

    private async Task<string?> Recover(Player player, LobbySession session, string login, string proof, string written)
    {
        Account? account = await store!.Ask(accounts => accounts.FindAsync(login));
        bool matches = await Task.Run(() => Secrets.Matches(Secrets.PlainCode(written), account?.RecoveryHash ?? Secrets.Nobody));
        if (account is null || !matches)
        {
            return Miss(player, login, WrongCode);
        }

        string code = Secrets.NewCode();
        (string password, string recovery) = await Task.Run(() => (Secrets.Hash(proof), Secrets.Hash(Secrets.PlainCode(code))));
        if (!await store.Ask(accounts => accounts.RecoverAsync(account, password, recovery)))
        {
            return WrongCode;
        }

        server.Log($"Account: '{login}' has a new password.");
        return await OpenAccount(player, session, account, code);
    }

    /// <summary>A code that is not empty: the player should see it and write it down.</summary>
    private async Task<string?> OpenAccount(Player player, LobbySession session, Account account, string code)
    {
        await store!.Ask(accounts => accounts.MarkLoginAsync(account.Id));
        await store.Ask(accounts => accounts.ClaimAsync(account.Id, session.OldKey));
        IReadOnlyList<OwnedCharacter> owned = await store.Ask(accounts => accounts.CharactersAsync(account.Id));
        string token = await NewToken(session, account);
        if (!IsWaiting(player, session))
        {
            return null;
        }

        if (code.Length > 0)
        {
            // Even when the account turns out to be busy: this code is never shown again.
            server.Network.Send(player, new AccountReplyMessage("", code));
        }

        if (IsAccountInUse(account.Id))
        {
            return Tr("Somebody is already playing on this account. If you lost the connection, try again in a minute.");
        }

        wrongPasswords.Clear(PairOf(player, account.Login));
        session.Account = account;
        logins[player.Id] = account.Login;
        session.Characters = owned;
        if (token.Length > 0)
        {
            server.Network.Send(player, new AccountTokenMessage(token));
        }

        SendCharacters(player, session);
        return null;
    }

    private bool IsAccountInUse(long account) =>
        lobby.Values.Any(session => session.Account?.Id == account)
        || characters.Values.Any(character => character.AccountId == account);
}
