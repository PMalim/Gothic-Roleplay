using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Client → server: an account form. Kind: <see cref="AccountRequest"/>. Proof is a SHA-256 of the login and password; the
/// password never leaves the game. Remember: answer with a token for the next login.
/// </summary>
[Message(39)]
public sealed record AccountMessage(byte Kind, string Login, string Proof, string Code, bool Remember);

/// <summary>
/// Client → server: a new character. OnlyCheck asks only about the name. A Key: a look for a character from before accounts.
/// </summary>
[Message(40)]
public sealed record CharacterCreateMessage(
    bool OnlyCheck,
    string Key,
    string Name,
    bool IsFemale,
    byte Skin,
    string Head,
    short Face,
    short Height,
    short Build);

[Message(41)]
public sealed record CharacterChooseMessage(string Key);

/// <summary>From the lobby or from the world. The token of the remembered login, or empty, stops working.</summary>
[Message(42)]
public sealed record LogoutMessage(string Token);

/// <summary>
/// Server → client: show signing in. Tones: "sex|body|name|faces after commas", Limits: height and build from-to.
/// </summary>
[Message(43)]
public sealed record LobbyMessage(string[] MaleHeads, string[] FemaleHeads, string[] Tones, short[] Limits);

/// <summary>Answer to an account form: an error or a new recovery code to show.</summary>
[Message(44)]
public sealed record AccountReplyMessage(string Error, string Code);

/// <summary>Server → client: a token to keep for the next login; empty: the kept one is no longer valid.</summary>
[Message(55)]
public sealed record AccountTokenMessage(string Token);

/// <summary>Characters of the account. Empty Heads: a character without a look.</summary>
[Message(45)]
public sealed record CharactersMessage(
    string Login,
    byte Limit,
    string[] Keys,
    string[] Names,
    string[] Times,
    bool[] Females,
    byte[] Skins,
    string[] Heads,
    short[] Faces,
    short[] Heights,
    short[] Builds);

/// <summary>Answer to a choice, a name check and the creation of a character; empty error: the name is free.</summary>
[Message(46)]
public sealed record CharacterReplyMessage(string Error);

/// <summary>The character entered the world. The client closes its windows and returns to the server's hour.</summary>
[Message(47)]
public sealed record WorldEnteredMessage(byte Hour, byte Minute);
