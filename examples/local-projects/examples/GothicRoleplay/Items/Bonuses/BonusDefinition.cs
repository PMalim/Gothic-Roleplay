using System.Text.Json.Serialization;

namespace GothicRoleplay.Items;

/// <summary>What happens when the same bonus reaches a player for the second time.</summary>
public enum BonusStacking
{
    /// <summary>The time starts anew.</summary>
    Refresh,
    /// <summary>The time adds up.</summary>
    Extend,
    /// <summary>The strength grows up to "maxStacks" and the time starts anew.</summary>
    Stack,
}

/// <summary>A temporary bonus or weakness. Ends after its time, after death and on leaving the game.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BonusDefinition
{
    public const double LongestSeconds = 86_400;

    public string Name { get; init; } = "";
    public double Seconds { get; init; }
    /// <summary>A sign on the screen.</summary>
    public BonusIcon Icon { get; init; }
    public Dictionary<PlayerAttribute, int> Attributes { get; init; } = [];
    public double HealthPerSecond { get; init; }
    public double ManaPerSecond { get; init; }
    public double StaminaPerSecond { get; init; }
    /// <summary>Change of the damage dealt in percent, e.g. 20.</summary>
    public int DamageDealt { get; init; }
    /// <summary>Change of the damage taken in percent, e.g. -15.</summary>
    public int DamageTaken { get; init; }
    /// <summary>An animation overlay from the server's mds.xml, e.g. HUMANS_SPRINT.MDS.</summary>
    public string? Overlay { get; init; }
    /// <summary>A visual effect on the character for the whole time.</summary>
    public string? Visual { get; init; }
    /// <summary>True: the effect "cure" ends it.</summary>
    public bool Harmful { get; init; }
    public BonusStacking Stacking { get; init; }
    public int MaxStacks { get; init; } = 1;

    /// <summary>A description in one line, e.g. "Strength +5, Dexterity -5".</summary>
    public string Details(int stacks = 1) => string.Join(", ", Parts(stacks).Select(part => $"{part.Name} {part.Value}"));

    /// <summary>The parts of the bonus one by one, with their icons.</summary>
    public IReadOnlyList<BonusPart> Parts(int stacks = 1)
    {
        var parts = Attributes.Select(item => new BonusPart(IconOf(item.Key), PlayerAttributes.NameOf(item.Key), ItemText.Signed(item.Value * stacks), item.Value > 0)).ToList();
        void Add(BonusIcon icon, string name, double value, string unit, bool isGood)
        {
            if (value != 0)
            {
                string text = (value > 0 ? "+" : "") + (value * stacks).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + unit;
                parts.Add(new BonusPart(icon, name, text, isGood));
            }
        }

        Add(BonusIcon.Health, Tr("Health"), HealthPerSecond, "/s", HealthPerSecond > 0);
        Add(BonusIcon.Mana, "Mana", ManaPerSecond, "/s", ManaPerSecond > 0);
        Add(BonusIcon.Speed, Tr("Stamina"), StaminaPerSecond, "/s", StaminaPerSecond > 0);
        Add(BonusIcon.Weapon, Tr("Damage dealt"), DamageDealt, "%", DamageDealt > 0);
        Add(BonusIcon.Shield, Tr("Damage taken"), DamageTaken, "%", DamageTaken < 0);
        return parts;
    }

    /// <summary>The icon from the file, or one that suits what the bonus does.</summary>
    public BonusIcon ShownIcon => Icon != BonusIcon.Auto ? Icon
        : Overlay is not null ? BonusIcon.Speed
        : Parts() is [var first, ..] ? first.Icon
        : BonusIcon.Spark;

    private static BonusIcon IconOf(PlayerAttribute attribute) => attribute switch
    {
        PlayerAttribute.MaxHealth => BonusIcon.Health,
        PlayerAttribute.MaxMana => BonusIcon.Mana,
        PlayerAttribute.Strength => BonusIcon.Strength,
        PlayerAttribute.Dexterity => BonusIcon.Dexterity,
        PlayerAttribute.OneHanded or PlayerAttribute.TwoHanded => BonusIcon.Weapon,
        PlayerAttribute.Bow or PlayerAttribute.Crossbow => BonusIcon.Bow,
        _ => BonusIcon.Magic,
    };

    internal void Check(string where)
    {
        if (Name.Length == 0 || Seconds is <= 0 or > LongestSeconds || MaxStacks is < 1 or > 100)
        {
            throw new InvalidDataException(Tr($"{where}: needs 'name', 'seconds' (up to 86400) and 'maxStacks' from 1 to 100."));
        }
    }
}
