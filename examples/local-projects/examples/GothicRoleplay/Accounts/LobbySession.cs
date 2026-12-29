using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;

namespace GothicRoleplay.Accounts;

/// <summary>Kind of the account form; the numbers are in the protocol (client: lobby/account.nut).</summary>
public enum AccountRequest : byte
{
    Login = 0,
    Register = 1,
    Recover = 2,
    /// <summary>The proof is a token from an earlier login, not a password.</summary>
    Token = 3,
}

/// <summary>
/// A prologue being played. The answers are remembered in the order they were sent, because the content may change meanwhile.
/// </summary>
internal sealed record RunningPrologue(OwnedCharacter Owned, PlayerRecord Record, string[] Homes, string[] Callings, string Clothes);

/// <summary>A player before entering the world: signing in, then choosing a character.</summary>
internal sealed class LobbySession(string oldKey)
{
    /// <summary>Key of the character from before accounts this player could have played.</summary>
    public string OldKey { get; } = oldKey;
    public Account? Account { get; set; }
    /// <summary>The player wants the next login to need no password.</summary>
    public bool Remembers { get; set; }
    public IReadOnlyList<OwnedCharacter> Characters { get; set; } = [];
    /// <summary>Waits for the database; further requests are skipped.</summary>
    public bool IsBusy { get; set; }

    /// <summary>The character being read from the database right now.</summary>
    public string Entering { get; set; } = "";

    /// <summary>The scene the player is watching before the first entry; null: none.</summary>
    public RunningPrologue? Prologue { get; set; }

    public OwnedCharacter? Find(string key) => Characters.FirstOrDefault(character => character.Key == key);
}
