using System.Text.Json.Serialization;

namespace GothicRoleplay.Items;

public readonly record struct EffectLine(string Text, string Value = "");

/// <summary>
/// An effect after using an item. A new kind: a class with <see cref="Apply"/> and an entry [JsonDerivedType] below.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonDerivedType(typeof(HealthEffect), "health")]
[JsonDerivedType(typeof(ManaEffect), "mana")]
[JsonDerivedType(typeof(StaminaEffect), "stamina")]
[JsonDerivedType(typeof(RaiseEffect), "raise")]
[JsonDerivedType(typeof(BonusEffect), "bonus")]
[JsonDerivedType(typeof(CureEffect), "cure")]
[JsonDerivedType(typeof(GiveEffect), "give")]
[JsonDerivedType(typeof(RecipeEffect), "recipe")]
[JsonDerivedType(typeof(MessageEffect), "message")]
[JsonDerivedType(typeof(VisualEffect), "visual")]
[JsonDerivedType(typeof(SoundEffect), "sound")]
public abstract record ItemEffect
{
    /// <summary>Chance 0-1; missing: always.</summary>
    public double? Chance { get; init; }

    public abstract void Apply(IItemUser user, string item, ItemBook book);

    public virtual IEnumerable<EffectLine> Describe(ItemBook book) => [];

    internal virtual void Check(string where, ItemBook book)
    {
        if (Chance is <= 0 or > 1)
        {
            throw new InvalidDataException(Tr($"{where}: 'chance' must be greater than 0 and not greater than 1."));
        }
    }

    protected static void Require(bool condition, string where, string problem)
    {
        if (!condition)
        {
            throw new InvalidDataException($"{where}: {problem}");
        }
    }

    protected static int Total(int amount, double percent, int maximum) =>
        amount + (int)Math.Round(maximum * percent / 100, MidpointRounding.AwayFromZero);

    protected static IEnumerable<EffectLine> Lines(string name, int amount, double percent)
    {
        if (amount != 0)
        {
            yield return new EffectLine(name, ItemText.Signed(amount));
        }

        if (percent != 0)
        {
            yield return new EffectLine(name, $"{(percent > 0 ? "+" : "")}{percent:0.#}%");
        }
    }
}
