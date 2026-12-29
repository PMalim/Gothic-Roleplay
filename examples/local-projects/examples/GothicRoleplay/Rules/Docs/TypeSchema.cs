using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GothicRoleplay.Dialogues;

namespace GothicRoleplay.Rules.Docs;

/// <summary>
/// A JSON schema read from the classes that load the content: a new field of a class shows at once in hints and in the forms
/// of the panel.
/// </summary>
internal sealed class TypeSchema
{
    /// <summary>
    /// Kinds of an object chosen by the field "type", e.g. item effects. A word of our own, because JSON Schema describes it
    /// at great length.
    /// </summary>
    public const string Kinds = "x-kinds";

    private readonly Dictionary<(Type, string), Func<JsonObject>> special = [];

    public JsonObject Definitions { get; } = new()
    {
        ["when"] = RuleSchema.Requirements(),
        ["do"] = RuleSchema.Actions(),
    };

    /// <summary>A field with a list of values its type does not show.</summary>
    public TypeSchema With(Type type, string property, Func<JsonObject> shape)
    {
        special[(type, property)] = shape;
        return this;
    }

    public JsonObject ShapeOf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(Requirement))
        {
            return Link("when");
        }

        if (type == typeof(StoryActions))
        {
            return Link("do");
        }

        if (type == typeof(DialogueLines))
        {
            return RuleSchema.AnyOf(RuleSchema.Of("string"), RuleSchema.List(RuleSchema.Of("string")));
        }

        if (type.IsEnum)
        {
            return new JsonObject { ["enum"] = new JsonArray([.. Enum.GetNames(type).Select(name => (JsonNode)name)]) };
        }

        if (Primitive(type) is { } primitive)
        {
            return RuleSchema.Of(primitive);
        }

        if (type == typeof(JsonElement))
        {
            return [];
        }

        return typeof(IEnumerable).IsAssignableFrom(type) ? Collection(type) : Reference(type);
    }

    /// <summary>Fields of this type directly, without a reference to a definition.</summary>
    public JsonObject Fields(Type type)
    {
        object? empty = type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null ? null : Activator.CreateInstance(type);
        var properties = new JsonObject();
        foreach (PropertyInfo property in type.GetProperties().Where(property => property.CanWrite && property.GetCustomAttribute<JsonIgnoreAttribute>() is null))
        {
            string name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name);
            JsonObject shape = special.TryGetValue((type, property.Name), out Func<JsonObject>? own) ? own() : ShapeOf(property.PropertyType);
            if (empty is not null && DefaultOf(property.GetValue(empty)) is { } value)
            {
                shape["default"] = value;
            }

            properties[name] = shape;
        }

        return new JsonObject { ["type"] = "object", ["additionalProperties"] = false, ["properties"] = properties };
    }

    /// <summary>Zero, false and an empty text say nothing.</summary>
    private static JsonValue? DefaultOf(object? value) => value switch
    {
        true => JsonValue.Create(true),
        int number when number != 0 => JsonValue.Create(number),
        double number when number != 0 => JsonValue.Create(number),
        float number when number != 0 => JsonValue.Create(number),
        string { Length: > 0 } text => JsonValue.Create(text),
        Enum name => JsonValue.Create(name.ToString()),
        _ => null,
    };

    private static string? Primitive(Type type) =>
        type == typeof(string) ? "string"
        : type == typeof(bool) ? "boolean"
        : type == typeof(int) ? "integer"
        : type == typeof(float) || type == typeof(double) ? "number"
        : null;

    private JsonObject Collection(Type type)
    {
        if (type.IsArray)
        {
            return RuleSchema.List(ShapeOf(type.GetElementType()!));
        }

        Type[] parts = type.GetGenericArguments();
        if (parts.Length != 2)
        {
            return RuleSchema.List(ShapeOf(parts[0]));
        }

        JsonObject map = RuleSchema.Map(ShapeOf(parts[1]));
        if (parts[0].IsEnum)
        {
            map["propertyNames"] = ShapeOf(parts[0]);
        }

        return map;
    }

    private JsonObject Reference(Type type)
    {
        if (!Definitions.ContainsKey(type.Name))
        {
            // Before the properties: a type may contain itself.
            var shape = new JsonObject();
            Definitions[type.Name] = shape;
            JsonObject full = type.GetCustomAttributes<JsonDerivedTypeAttribute>().ToArray() is { Length: > 0 } kinds ? KindsOf(kinds) : Fields(type);
            foreach ((string name, JsonNode? value) in full.ToArray())
            {
                full.Remove(name);
                shape[name] = value;
            }
        }

        return Link(type.Name);
    }

    private JsonObject KindsOf(IEnumerable<JsonDerivedTypeAttribute> kinds) => new()
    {
        ["type"] = "object",
        [Kinds] = new JsonObject(kinds.Select(kind => KeyValuePair.Create((string)kind.TypeDiscriminator!, (JsonNode?)Reference(kind.DerivedType)))),
    };

    private static JsonObject Link(string definition) => new() { ["$ref"] = $"#/$defs/{definition}" };
}
