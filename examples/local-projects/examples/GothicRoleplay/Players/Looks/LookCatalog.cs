namespace GothicRoleplay.Players.Looks;

/// <summary>A complexion: a body texture and the faces of the same shade.</summary>
public sealed record SkinTone(bool IsFemale, int Skin, string Name, IReadOnlyList<int> Faces);

/// <summary>
/// What a character can be made of in the creator. The client gets this list, and the server checks with it what the client
/// sent back.
/// </summary>
public static class LookCatalog
{
    public const int LowestHeight = 92;
    public const int HighestHeight = 108;
    public const int ThinnestBuild = -60;
    public const int WidestBuild = 140;

    public static IReadOnlyList<string> MaleHeads { get; } =
        ["HUM_HEAD_BALD", "HUM_HEAD_FATBALD", "HUM_HEAD_FIGHTER", "HUM_HEAD_PONY", "HUM_HEAD_THIEF", "HUM_HEAD_PSIONIC"];

    public static IReadOnlyList<string> FemaleHeads { get; } =
        ["HUM_HEAD_BABE", "HUM_HEAD_BABE1", "HUM_HEAD_BABE4", "HUM_HEAD_BABE6", "HUM_HEAD_BABE8", "HUM_HEAD_BABEHAIR"];

    /// <summary>Matched as in characters of the game, so the neck has the same colour as the face.</summary>
    public static IReadOnlyList<SkinTone> Tones { get; } =
    [
        new(false, 0, Tr("Pale"), [.. Enumerable.Range(41, 17)]),
        new(false, 1, Tr("Fair"), [.. Enumerable.Range(58, 62), 2, 6, 7, 10, 14, 16, 18, 20, 21, 22, 24, 27, 32, 33, 34, 35, 36, 37]),
        new(false, 2, Tr("Swarthy"), [.. Enumerable.Range(120, 9), 8, 15, 30, 40]),
        new(false, 3, Tr("Dark"), [.. Enumerable.Range(129, 8), 4, 11, 12, 17, 28]),
        new(true, 4, Tr("Pale"), [151, 147, 148, 149]),
        new(true, 5, Tr("Fair"), [137, 138, 140, 143, 144, 145, 146, 147, 148, 149, 150, 152, 153, 154, 155, 156]),
        new(true, 6, Tr("Swarthy"), [141, 158]),
        new(true, 7, Tr("Dark"), [142, 157]),
    ];

    public static bool Allows(CharacterLook look) =>
        (look.IsFemale ? FemaleHeads : MaleHeads).Contains(look.Head)
        && look.Height is >= LowestHeight and <= HighestHeight
        && look.Build is >= ThinnestBuild and <= WidestBuild
        && Tones.Any(tone => tone.IsFemale == look.IsFemale && tone.Skin == look.Skin && tone.Faces.Contains(look.Face));
}
