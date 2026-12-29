using System.Text.Json;

namespace GothicRoleplay.Rules.Requirements;

/// <summary>Joining requirements: one of many, and negation.</summary>
internal static class LogicRequirements
{
    public static IReadOnlyList<RuleKind<RequirementRule>> All { get; } =
    [
        new("any", RuleShape.Requirements, "one set of requirements from the list is enough", """[{ "gold": 100 }, { "guild": "GIL_MIL" }]""", value =>
        {
            Requirement[] options = value.ValueKind == JsonValueKind.Array
                ? [.. value.EnumerateArray().Select(Requirement.Read)]
                : throw RuleJson.Wrong(value, Tr("a list [ { }, { } ]"));
            return new RequirementRule(
                story => options.Any(option => option.IsMet(story)),
                catalog => Array.ForEach(options, option => option.Check(catalog)));
        }),
        new("not", RuleShape.Requirement, "this set of requirements is not met", """{ "guild": "GIL_BDT" }""", value =>
        {
            Requirement inner = Requirement.Read(value);
            return new RequirementRule(story => !inner.IsMet(story), inner.Check);
        }),
    ];
}
