using GothicRoleplay.Items;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay.WorldData;

/// <summary>Damage, protection and requirements of an item from the body of its instance.</summary>
internal static class GothicGear
{
    private const int Conditions = 3;

    /// <summary>COND_ATR → attribute of the player.</summary>
    private static readonly Dictionary<int, PlayerAttribute> Attributes = new()
    {
        [1] = PlayerAttribute.MaxHealth,
        [3] = PlayerAttribute.MaxMana,
        [4] = PlayerAttribute.Strength,
        [5] = PlayerAttribute.Dexterity,
    };

    /// <summary>Jewels protect by a script, so the numbers are only in their description.</summary>
    private static readonly (string Text, DamageKind[] Kinds)[] Described =
    [
        (GameWords.WeaponProtection, [DamageKind.Edge, DamageKind.Blunt]),
        (GameWords.ArrowProtection, [DamageKind.Point]),
        (GameWords.FireProtection, [DamageKind.Fire]),
        (GameWords.MagicProtection, [DamageKind.Magic]),
    ];

    private static readonly string[] SpellDamage = [GameWords.Damage, GameWords.MagicDamage, GameWords.FireDamage];

    public static GearStats? Read(ItemKind kind, IReadOnlyList<ScriptAssignment> body, IReadOnlyList<string> facts, string? manaSymbol)
    {
        if (!ItemInfo.IsWornKind(kind))
        {
            return null;
        }

        bool isSpell = kind is ItemKind.Rune or ItemKind.Scroll;
        int damage = isSpell ? SpellDamage.Select(text => Fact(facts, text)).FirstOrDefault(value => value > 0) : Number(body, "C_ITEM.DAMAGETOTAL");
        Protection protection = kind == ItemKind.Jewelry
            ? Protection.From(against => Fact(facts, Described.First(line => line.Kinds.Contains(against)).Text))
            : Protection.From(against => Number(body, "C_ITEM.PROTECTION", DamageKinds.IndexOf(against)));
        int mana = kind == ItemKind.Rune ? Fact(facts, GameWords.ManaCost) : 0;

        return new GearStats
        {
            Damage = damage > 0 ? damage : null,
            DamageType = isSpell ? null : DamageKinds.In((uint)Number(body, "C_ITEM.DAMAGETYPE")).Cast<DamageKind?>().FirstOrDefault(),
            Protection = protection == new Protection() ? null : protection,
            Requires = RequiresOf(body, isSpell),
            Mana = mana > 0 ? mana : null,
            ManaSymbol = mana > 0 ? manaSymbol : null,
            Spell = isSpell && Number(body, "C_ITEM.SPELL") is > 0 and int spell ? spell : null,
        };
    }

    private static Dictionary<PlayerAttribute, int> RequiresOf(IReadOnlyList<ScriptAssignment> body, bool isSpell)
    {
        var needs = new Dictionary<PlayerAttribute, int>();
        for (int i = 0; i < Conditions && !isSpell; i++)
        {
            int value = Number(body, "C_ITEM.COND_VALUE", i);
            if (value > 0 && Attributes.TryGetValue(Number(body, "C_ITEM.COND_ATR", i), out PlayerAttribute attribute))
            {
                needs[attribute] = value;
            }
        }

        if (Number(body, "C_ITEM.MAG_CIRCLE") is > 0 and int circle)
        {
            needs[PlayerAttribute.MagicLevel] = circle;
        }

        return needs;
    }

    private static int Number(IReadOnlyList<ScriptAssignment> body, string field, int index = 0) =>
        body.LastOrDefault(assignment => assignment.Field == field && assignment.Index == index)?.Value as int? ?? 0;

    private static int Fact(IReadOnlyList<string> facts, string text) =>
        facts.FirstOrDefault(fact => fact.StartsWith(text + ": ", StringComparison.Ordinal)) is { } found && int.TryParse(found[(text.Length + 2)..], out int value) ? value : 0;
}
