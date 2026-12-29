namespace GothicRoleplay.Items.Gear;

/// <summary>
/// A hit the game counted with its own numbers. <see cref="Corrected"/> counts it with the same formula for ours and adds
/// the difference, so the rest (e.g. bonuses of the game) stays. The formula of Gothic II: attribute + damage − protection,
/// and a melee strike without a critical hit is a tenth of that. At least 5.
/// </summary>
public sealed record Blow
{
    private const int Least = 5;

    public required int Reported { get; init; }
    public required IReadOnlyList<DamageKind> Kinds { get; init; }
    /// <summary>Kind of damage after the change; null: as in the game.</summary>
    public DamageKind? NewKind { get; init; }
    /// <summary>Strength or dexterity added to the damage.</summary>
    public int Attribute { get; init; }
    public int GameDamage { get; init; }
    public int OurDamage { get; init; }
    public required Func<DamageKind, int> GameProtection { get; init; }
    public required Func<DamageKind, int> OurProtection { get; init; }
    /// <summary>A human strikes with a melee weapon: without a critical hit a tenth is left.</summary>
    public bool CanGlance { get; init; }

    public int Corrected()
    {
        if (Kinds.Count == 0)
        {
            return Reported;
        }

        int game = Force(GameDamage, Kinds, GameProtection);
        int ours = Force(OurDamage, NewKind is { } kind ? [kind] : Kinds, OurProtection);
        if (game == ours)
        {
            return Reported;
        }

        bool isGlancing = CanGlance && Math.Abs(Reported - Glancing(game)) < Math.Abs(Reported - Full(game));
        int change = isGlancing ? Glancing(ours) - Glancing(game) : Full(ours) - Full(game);
        return Math.Max(Least, Reported + change);
    }

    private int Force(int damage, IReadOnlyList<DamageKind> kinds, Func<DamageKind, int> protection) =>
        kinds.Sum(kind => Math.Max(0, (Attribute + damage) / kinds.Count - protection(kind)));

    private static int Full(int force) => Math.Max(Least, force);

    private static int Glancing(int force) => Math.Max(Least, (force - 1) / 10);
}
