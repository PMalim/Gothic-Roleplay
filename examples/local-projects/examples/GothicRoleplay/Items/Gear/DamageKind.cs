namespace GothicRoleplay.Items.Gear;

/// <summary>Kind of damage. The number is the bit from the game (DAM_*).</summary>
public enum DamageKind
{
    Blunt = 2,
    Edge = 4,
    Fire = 8,
    Magic = 32,
    Point = 64,
}

public static class DamageKinds
{
    public static readonly IReadOnlyList<DamageKind> All = Enum.GetValues<DamageKind>();

    /// <summary>Kinds written in the bits of the game.</summary>
    public static IReadOnlyList<DamageKind> In(uint flags) => [.. All.Where(kind => (flags & (uint)kind) != 0)];

    /// <summary>Number from the game (PROT_*, DAM_INDEX_*) under which the protection stands.</summary>
    public static int IndexOf(DamageKind kind) => int.Log2((int)kind);
}
