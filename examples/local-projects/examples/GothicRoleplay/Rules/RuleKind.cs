using System.Text.Json;

namespace GothicRoleplay.Rules;

/// <summary>Shape of a value in JSON: for the schema with hints and for the documentation.</summary>
public enum RuleShape
{
    Flag,
    Number,
    Fraction,
    Text,
    Names,
    Items,
    Amounts,
    Range,
    Ranges,
    Hours,
    Cooldown,
    Point,
    Effects,
    Requirement,
    Requirements,
}

/// <summary>A kind of requirement or action: name in JSON, description, example value and how it is read.</summary>
public sealed record RuleKind<T>(string Name, RuleShape Shape, string Help, string Example, Func<JsonElement, T> Read)
{
    /// <summary>Translated when read, because the kinds are made once and the language may be loaded later.</summary>
    public string Help { get => Tr(field); init; } = Help;
}
