namespace GothicRoleplay.Items;

/// <summary>Attributes an item can check or change.</summary>
public enum PlayerAttribute
{
    MaxHealth,
    MaxMana,
    Strength,
    Dexterity,
    OneHanded,
    TwoHanded,
    Bow,
    Crossbow,
    MagicLevel,
}

public static class PlayerAttributes
{
    public static readonly IReadOnlyList<PlayerAttribute> All = Enum.GetValues<PlayerAttribute>();

    public static string NameOf(PlayerAttribute attribute) => attribute switch
    {
        PlayerAttribute.MaxHealth => Tr("Max. health"),
        PlayerAttribute.MaxMana => Tr("Max. mana"),
        PlayerAttribute.Strength => Tr("Strength"),
        PlayerAttribute.Dexterity => Tr("Dexterity"),
        PlayerAttribute.OneHanded => Tr("One-handed weapon"),
        PlayerAttribute.TwoHanded => Tr("Two-handed weapon"),
        PlayerAttribute.Bow => Tr("Bow"),
        PlayerAttribute.Crossbow => Tr("Crossbow"),
        _ => Tr("Circle of magic"),
    };

    /// <summary>The value within the limits the game accepts.</summary>
    public static int Limit(PlayerAttribute attribute, int value) => attribute switch
    {
        PlayerAttribute.MaxHealth => Math.Max(1, value),
        PlayerAttribute.MagicLevel => Math.Clamp(value, 0, 6),
        PlayerAttribute.OneHanded or PlayerAttribute.TwoHanded or PlayerAttribute.Bow or PlayerAttribute.Crossbow => Math.Clamp(value, 0, 100),
        _ => Math.Max(0, value),
    };
}
