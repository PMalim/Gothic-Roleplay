using System.Text.Json.Serialization;

namespace GothicRoleplay.Items.Gear;

/// <summary>Numbers of a weapon, armour, rune or jewel: from the game or after our changes.</summary>
public sealed record GearStats
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Damage { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DamageKind? DamageType { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Protection? Protection { get; init; }
    public Dictionary<PlayerAttribute, int> Requires { get; init; } = [];
    /// <summary>Mana taken by a spell from a rune.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Mana { get; init; }
    /// <summary>The constant from the game scripts with the cost of the spell, e.g. SPL_COST_FIREBOLT.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ManaSymbol { get; init; }
    /// <summary>Number of the spell of a rune or scroll.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Spell { get; init; }

    public int Against(DamageKind kind) => Protection?.Against(kind) ?? 0;

    /// <summary>The same numbers after the changes from items.json. A field missing there stays from the game.</summary>
    public GearStats With(ItemDefinition changes) => this with
    {
        Damage = changes.Damage ?? Damage,
        DamageType = changes.DamageType ?? DamageType,
        Protection = changes.Protection ?? Protection,
        Mana = changes.Mana ?? Mana,
        Requires = changes.HasStats ? changes.Requires : Requires,
    };
}
