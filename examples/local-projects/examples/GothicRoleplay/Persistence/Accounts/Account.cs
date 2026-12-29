using GothicRoleplay.Players.Looks;

namespace GothicRoleplay.Persistence.Accounts;

public sealed record Account
{
    public long Id { get; init; }
    public string Login { get; init; } = "";
    public string PasswordHash { get; init; } = "";
    public string RecoveryHash { get; init; } = "";
}

/// <summary>A character on the selection list. Without a look: from before accounts, so it goes to the creator first.</summary>
public sealed record OwnedCharacter(string Key, string Name, long PlaySeconds, DateTimeOffset LastSeenAt, CharacterLook? Look);

/// <summary>A new character to save.</summary>
public sealed record NewCharacter(string Key, string Name, string World, CharacterLook Look);
