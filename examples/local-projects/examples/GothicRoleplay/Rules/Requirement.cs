using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Rules.Requirements;

namespace GothicRoleplay.Rules;

/// <summary>One checked condition and a check of the names it uses.</summary>
public sealed record RequirementRule(Func<IStoryView, bool> IsMet, Action<RuleCatalog>? Check = null);

/// <summary>
/// Requirements from the field "when": { "item": { "ITFO_BREAD": 2 }, "attitude": "friend" }. All have to be met; an empty
/// object always matches.
/// </summary>
[JsonConverter(typeof(RequirementConverter))]
public sealed class Requirement(IReadOnlyList<RequirementRule> rules)
{
    public static readonly Requirement None = new([]);

    public static IReadOnlyList<RuleKind<RequirementRule>> Kinds { get; } =
    [
        .. ItemRequirements.All,
        .. RelationRequirements.All,
        .. MissionRequirements.All,
        .. DialogueRequirements.All,
        .. PlayerRequirements.All,
        .. LifeRequirements.All,
        .. WorldRequirements.All,
        .. LogicRequirements.All,
    ];

    private static readonly Dictionary<string, RuleKind<RequirementRule>> ByName =
        Kinds.ToDictionary(kind => kind.Name, StringComparer.OrdinalIgnoreCase);

    public bool IsEmpty => rules.Count == 0;

    public bool IsMet(IStoryView story) => rules.All(rule => rule.IsMet(story));

    public void Check(RuleCatalog catalog)
    {
        foreach (RequirementRule rule in rules)
        {
            rule.Check?.Invoke(catalog);
        }
    }

    public static Requirement Read(JsonElement json) =>
        new([.. RuleJson.Properties(json).Select(property => ByName.TryGetValue(property.Name, out RuleKind<RequirementRule>? kind)
            ? RuleJson.Within(kind.Name, () => kind.Read(property.Value))
            : throw RuleJson.Unknown(Tr("such requirement"), property.Name, ByName.Keys))]);

    private sealed class RequirementConverter : JsonConverter<Requirement>
    {
        public override Requirement Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            Requirement.Read(JsonElement.ParseValue(ref reader));

        public override void Write(Utf8JsonWriter writer, Requirement value, JsonSerializerOptions options) =>
            throw new NotSupportedException("Requirements are never written.");
    }
}
