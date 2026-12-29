using System.Security.Cryptography;
using GothicRoleplay.Accounts;
using GothicRoleplay.Items;
using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Looks;

namespace GothicRoleplay;

/// <summary>The list of characters of an account and creating a new one.</summary>
public sealed partial class Gamemode
{
    private const int CharacterLimit = 4;
    private const int CharacterKeyLength = 16;

    private void SendCharacters(Player player, LobbySession session)
    {
        IReadOnlyList<OwnedCharacter> owned = session.Characters;
        server.Network.Send(player, new CharactersMessage(
            session.Account!.Login,
            CharacterLimit,
            [.. owned.Select(character => character.Key)],
            [.. owned.Select(character => character.Name)],
            [.. owned.Select(character => TimeOf(character.PlaySeconds))],
            [.. owned.Select(character => character.Look?.IsFemale ?? false)],
            [.. owned.Select(character => (byte)(character.Look?.Skin ?? 0))],
            [.. owned.Select(character => character.Look?.Head ?? "")],
            [.. owned.Select(character => (short)(character.Look?.Face ?? 0))],
            [.. owned.Select(character => (short)(character.Look?.Height ?? 100))],
            [.. owned.Select(character => (short)(character.Look?.Build ?? 0))]));
    }

    private static string TimeOf(long seconds) =>
        seconds < 60 ? Tr("Never played") : seconds < 3600 ? $"{seconds / 60} min w grze" : $"{seconds / 3600} godz. w grze";

    private void RefuseCharacter(Player player, string problem) => server.Network.Send(player, new CharacterReplyMessage(problem));

    private void ReceiveCharacter(Player player, CharacterCreateMessage message)
    {
        if (!TryLobby(player, out LobbySession? session) || session.Account is not { } account)
        {
            return;
        }

        var look = new CharacterLook(message.IsFemale, message.Skin, message.Head, message.Face, message.Height, message.Build);
        string? problem = !message.OnlyCheck && !LookCatalog.Allows(look)
            ? Tr("The server does not know this look. Choose it again.")
            : message.Key.Length > 0 ? null : CharacterName.ProblemWith(message.Name) ?? LackOfRoom(session);
        if (problem is not null)
        {
            RefuseCharacter(player, problem);
            return;
        }

        Work(player, session, text => RefuseCharacter(player, text), () => message switch
        {
            { OnlyCheck: true } => CheckName(player, session, message.Name),
            { Key.Length: > 0 } => GiveLook(player, session, account, message.Key, look),
            _ => CreateCharacter(player, session, account, message.Name, look),
        });
    }

    private static string? LackOfRoom(LobbySession session) =>
        session.Characters.Count >= CharacterLimit ? Tr($"The account already has {CharacterLimit} characters.") : null;

    private async Task<string?> CheckName(Player player, LobbySession session, string name)
    {
        if (await store!.Ask(accounts => accounts.IsNameTakenAsync(name)))
        {
            return Tr("This name is taken.");
        }

        if (IsWaiting(player, session))
        {
            RefuseCharacter(player, "");
        }

        return null;
    }

    private async Task<string?> CreateCharacter(Player player, LobbySession session, Account account, string name, CharacterLook look)
    {
        string key = RandomNumberGenerator.GetHexString(CharacterKeyLength, lowercase: true);
        var character = new NewCharacter(key, name, director.Content.Settings.World, look);
        if (!await store!.Ask(accounts => accounts.CreateCharacterAsync(account.Id, character, CharacterLimit)))
        {
            return Tr("This name is taken.");
        }

        server.Log($"Account: '{account.Login}' has a new character {name}.");
        await Refresh(player, session, account);
        return null;
    }

    private async Task<string?> GiveLook(Player player, LobbySession session, Account account, string key, CharacterLook look)
    {
        if (!await store!.Ask(accounts => accounts.GiveLookAsync(account.Id, key, look)))
        {
            return Tr("This character already has a look.");
        }

        await Refresh(player, session, account);
        return null;
    }

    private async Task Refresh(Player player, LobbySession session, Account account)
    {
        session.Characters = await store!.Ask(accounts => accounts.CharactersAsync(account.Id));
        if (IsWaiting(player, session))
        {
            SendCharacters(player, session);
        }
    }
}
