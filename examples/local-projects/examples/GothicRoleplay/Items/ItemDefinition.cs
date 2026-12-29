using System.Text.Json.Serialization;
using GothicRoleplay.Items.Gear;

namespace GothicRoleplay.Items;

/// <summary>What an item does after use. The key in items.json is its instance from the game.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ItemDefinition
{
    private const int MostGold = 1_000_000;
    private const int MostPoints = 10_000;

    /// <summary>Name in the inventory and trade instead of the one from the game.</summary>
    public string? Name { get; init; }
    /// <summary>Worth in gold instead of the one from the game; markets count prices from it. 0: nobody trades it.</summary>
    public int? Value { get; init; }
    /// <summary>Damage of the weapon or spell; missing: as in the game.</summary>
    public int? Damage { get; init; }
    /// <summary>Kind of damage of the weapon; missing: as in the game.</summary>
    public DamageKind? DamageType { get; init; }
    /// <summary>Protection the equipped item gives; missing: as in the game.</summary>
    public Protection? Protection { get; init; }
    /// <summary>Cost of the spell of a rune; missing: as in the game.</summary>
    public int? Mana { get; init; }
    /// <summary>An animation from the section "animations"; missing: works at once, without a move.</summary>
    public string? Animation { get; init; }
    /// <summary>How long the activity takes; missing: the time of the animation.</summary>
    public double? Seconds { get; init; }
    /// <summary>true: the item does not disappear after use.</summary>
    public bool Reusable { get; init; }
    /// <summary>Seconds after which it can be used again.</summary>
    public double Cooldown { get; init; }
    /// <summary>Items with the same group cool down together.</summary>
    public string? CooldownGroup { get; init; }
    /// <summary>true: can be used with a weapon drawn.</summary>
    public bool WhileFighting { get; init; }
    public Dictionary<PlayerAttribute, int> Requires { get; init; } = [];
    public List<ItemEffect> Effects { get; init; } = [];

    /// <summary>An entry of a weapon or armour may have only a name: the game equips it and nothing uses it up.</summary>
    [JsonIgnore]
    public bool DoesSomething => Animation is not null || Effects.Count > 0;

    /// <summary>Changes the numbers of an equipped item. Then its "requires" counts too, even an empty one.</summary>
    [JsonIgnore]
    public bool HasStats => Damage is not null || DamageType is not null || Protection is not null || Mana is not null || Requires.Count > 0;

    public string CooldownKeyOf(string item) => CooldownGroup ?? item.ToUpperInvariant();

    /// <summary>Description for the card in the inventory: pairs "text|value".</summary>
    public IReadOnlyList<string> Describe(ItemBook book)
    {
        var lines = new List<string>();
        foreach (ItemEffect effect in Effects)
        {
            string chance = effect.Chance is { } value ? $" ({value * 100:0}% szans)" : "";
            lines.AddRange(effect.Describe(book).Select(line => $"{line.Text}{chance}|{line.Value}"));
        }

        lines.AddRange(Requires.Select(need => Tr($"Requires: {PlayerAttributes.NameOf(need.Key)}|{need.Value}")));
        if (Cooldown > 0)
        {
            lines.Add(Tr($"Cooldown|{ItemText.Time(Cooldown)}"));
        }

        return lines;
    }

    internal void Check(string where, ItemBook book)
    {
        if (Animation is not null && !book.Animations.ContainsKey(Animation))
        {
            throw new InvalidDataException(Tr($"{where}: there is no animation '{Animation}'."));
        }

        if (Seconds is < 0 or > 600 || Cooldown is < 0 or > 86_400)
        {
            throw new InvalidDataException(Tr($"{where}: 'seconds' can be up to 600, and 'cooldown' up to 86400 seconds."));
        }

        if (Value is < 0 or > MostGold || Damage is < 0 or > MostPoints || Mana is < 0 or > MostPoints)
        {
            throw new InvalidDataException(Tr($"{where}: 'value' can be from 0 to {MostGold}, and 'damage' and 'mana' from 0 to {MostPoints}."));
        }

        if (Protection is { } protection && DamageKinds.All.Any(kind => protection.Against(kind) is < 0 or > MostPoints))
        {
            throw new InvalidDataException(Tr($"{where}: protection can be from 0 to {MostPoints}."));
        }

        foreach (ItemEffect effect in Effects)
        {
            effect.Check(where, book);
        }
    }
}
