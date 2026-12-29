using System.Text.Json.Nodes;

namespace GothicRoleplay.Rules.Docs;

/// <summary>Shapes of requirements and actions in JSON Schema: an editor suggests names and underlines errors.</summary>
internal static class RuleSchema
{
    public static JsonObject Requirements() => Rules(Requirement.Kinds);

    public static JsonObject Actions() => new()
    {
        ["anyOf"] = new JsonArray(Rules(StoryActions.Kinds), List(Rules(StoryActions.Kinds))),
    };

    private static JsonObject Rules<T>(IEnumerable<RuleKind<T>> kinds)
    {
        var properties = new JsonObject();
        foreach (RuleKind<T> kind in kinds)
        {
            JsonObject shape = ShapeOf(kind.Shape);
            shape["description"] = Tr($"{kind.Help}. E.g. {kind.Example}");
            properties[kind.Name] = shape;
        }

        return new JsonObject { ["type"] = "object", ["additionalProperties"] = false, ["properties"] = properties };
    }

    private static JsonObject ShapeOf(RuleShape shape) => shape switch
    {
        RuleShape.Flag => Of("boolean"),
        RuleShape.Number => Of("integer"),
        RuleShape.Fraction => Of("number"),
        RuleShape.Text => Of("string"),
        RuleShape.Names => AnyOf(Of("string"), List(Of("string"))),
        RuleShape.Items => AnyOf(Of("string"), List(Of("string")), Map(Of("integer"))),
        RuleShape.Amounts => AnyOf(Of("integer"), Of("string"), Map(Of("integer"))),
        RuleShape.Range => Range(),
        RuleShape.Ranges => AnyOf(Range(), Map(Range())),
        RuleShape.Hours => List(Of("string")),
        RuleShape.Cooldown => Object(("fact", Of("string")), ("minutes", Of("number"))),
        RuleShape.Point => Object(("x", Of("number")), ("y", Of("number")), ("z", Of("number")), ("angle", Of("number"))),
        RuleShape.Effects => List(Of("object")),
        RuleShape.Requirement => new JsonObject { ["$ref"] = "#/$defs/when" },
        _ => List(new JsonObject { ["$ref"] = "#/$defs/when" }),
    };

    public static JsonObject Of(string type) => new() { ["type"] = type };

    public static JsonObject List(JsonNode item) => new() { ["type"] = "array", ["items"] = item };

    public static JsonObject Map(JsonNode value) => new() { ["type"] = "object", ["additionalProperties"] = value };

    public static JsonObject AnyOf(params JsonNode[] options) => new() { ["anyOf"] = new JsonArray(options) };

    public static JsonObject Object(params (string Name, JsonNode Shape)[] properties)
    {
        var shapes = new JsonObject();
        foreach ((string name, JsonNode shape) in properties)
        {
            shapes[name] = shape;
        }

        return new JsonObject { ["type"] = "object", ["additionalProperties"] = false, ["properties"] = shapes };
    }

    private static JsonObject Range() => AnyOf(Of("integer"), Object(("min", Of("integer")), ("max", Of("integer"))));
}
