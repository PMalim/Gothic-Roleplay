namespace GothicRoleplay.Players.Looks;

/// <summary>Look of a character: texture numbers and model names from the game. Height and build in percent.</summary>
public sealed record CharacterLook(bool IsFemale, int Skin, string Head, int Face, int Height, int Build)
{
    public const string FemaleOverlay = "HUMANS_BABE.MDS";

    public string Body => IsFemale ? "HUM_BODY_BABE0" : "HUM_BODY_NAKED0";
}
