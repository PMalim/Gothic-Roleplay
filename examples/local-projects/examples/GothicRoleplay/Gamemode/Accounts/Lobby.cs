using System.Diagnostics.CodeAnalysis;
using GothicOnline.Network;
using GothicRoleplay.Accounts;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Looks;

namespace GothicRoleplay;

/// <summary>
/// The lobby: a player stands alone in their own virtual world until they sign in and choose a character. Only then their
/// <see cref="PlayerCharacter"/> is made.
/// </summary>
public sealed partial class Gamemode
{
    private const int LobbyWorlds = 1000;
    private const string LobbyName = "Newcomer-";

    private static readonly PacketLimits AccountLimits = new(maximumBytes: 512, messagesPerSecond: 3);

    private readonly Dictionary<PlayerId, LobbySession> lobby = [];

    private void StartAccounts()
    {
        server.Network.Register<LobbyMessage>();
        server.Network.Register<AccountReplyMessage>();
        server.Network.Register<AccountTokenMessage>();
        server.Network.Register<CharactersMessage>();
        server.Network.Register<CharacterReplyMessage>();
        server.Network.Register<WorldEnteredMessage>();
        server.Network.Register<PrologueMessage>();
        server.Network.On<PrologueDoneMessage>(FinishPrologue, AccountLimits);
        server.Network.On<AccountMessage>(ReceiveAccount, AccountLimits);
        server.Network.On<CharacterCreateMessage>(ReceiveCharacter, AccountLimits);
        server.Network.On<CharacterChooseMessage>((player, message) => ChooseCharacter(player, message.Key), AccountLimits);
        server.Network.On<LogoutMessage>((player, message) => LogOut(player, message.Token), AccountLimits);
        server.Events.PlayerDisconnected.Subscribe(e => lobby.Remove(e.Player.Id));
        director.IsPlaying = player => !lobby.ContainsKey(player.Id);
    }

    private void EnterLobby(Player player, string oldKey)
    {
        lobby[player.Id] = new LobbySession(oldKey);
        logins.Remove(player.Id);
        // The names of characters have to stay free: G2O refuses two players with one name.
        player.Name = LobbyName + player.Id.Value;
        player.VirtualWorld = new VirtualWorldId(LobbyWorlds + player.Id.Value);
        ShowLogin(player);
    }

    private void ShowLogin(Player player) => server.Network.Send(player, new LobbyMessage(
        [.. LookCatalog.MaleHeads],
        [.. LookCatalog.FemaleHeads],
        [.. LookCatalog.Tones.Select(tone => string.Join('|', tone.IsFemale ? 1 : 0, tone.Skin, tone.Name, string.Join(',', tone.Faces)))],
        [LookCatalog.LowestHeight, LookCatalog.HighestHeight, LookCatalog.ThinnestBuild, LookCatalog.WidestBuild]));

    private bool TryLobby(Player player, [NotNullWhen(true)] out LobbySession? session) =>
        lobby.TryGetValue(player.Id, out session) && !session.IsBusy && store is not null;

    /// <summary>Database work for a player in the lobby. The returned text is an error for them; null: it worked.</summary>
    private void Work(Player player, LobbySession session, Action<string> refuse, Func<Task<string?>> work)
    {
        session.IsBusy = true;
        server.Run(async () =>
        {
            string? problem;
            try
            {
                problem = await work();
            }
            catch (Exception error) when (error is Npgsql.NpgsqlException or TimeoutException or IOException or System.Net.Sockets.SocketException)
            {
                server.Log($"Database: the player's account failed: {error.Message}");
                problem = Tr("The server database does not answer. Try again in a moment.");
            }
            finally
            {
                session.IsBusy = false;
            }

            if (problem is not null && IsWaiting(player, session))
            {
                refuse(problem);
            }
        });
    }

    private bool IsWaiting(Player player, LobbySession session) =>
        player.IsValid && lobby.GetValueOrDefault(player.Id) == session;
}
