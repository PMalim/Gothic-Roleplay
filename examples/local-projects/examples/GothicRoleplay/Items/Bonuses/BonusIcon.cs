namespace GothicRoleplay.Items;

/// <summary>
/// Icon of a bonus on the player's screen. Pictures: tools/ui-textures, names on the game side:
/// player/items/bonuses/icons.nut.
/// </summary>
public enum BonusIcon
{
    /// <summary>Chosen by the game from the first part of the bonus.</summary>
    Auto,
    Spark,
    Speed,
    Food,
    Drink,
    Herb,
    Poison,
    Music,
    Health,
    Mana,
    Strength,
    Dexterity,
    Weapon,
    Bow,
    Magic,
    Shield,
}

/// <summary>One part of a bonus, e.g. the sign of a heart and "+2/s".</summary>
public sealed record BonusPart(BonusIcon Icon, string Name, string Value, bool IsGood)
{
    /// <summary>The form for the client: "Health|+2/s|1".</summary>
    public override string ToString() => $"{Icon}|{Value}|{(IsGood ? 1 : 0)}";
}
