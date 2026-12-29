using System.Text.Json;

namespace GothicRoleplay.Rules;

/// <summary>Reading the values of rules. A wrong shape always ends with an error and a hint.</summary>
internal static class RuleJson
{
    public static IEnumerable<JsonProperty> Properties(JsonElement json) =>
        json.ValueKind == JsonValueKind.Object ? json.EnumerateObject() : throw Wrong(json, Tr("an object { }"));

    public static string Text(JsonElement json) =>
        json.ValueKind == JsonValueKind.String && json.GetString() is { Length: > 0 } text ? text : throw Wrong(json, Tr("text"));

    public static int Number(JsonElement json) =>
        json.ValueKind == JsonValueKind.Number && json.TryGetInt32(out int number) ? number : throw Wrong(json, Tr("a whole number"));

    public static double Fraction(JsonElement json) =>
        json.ValueKind == JsonValueKind.Number ? json.GetDouble() : throw Wrong(json, Tr("a number"));

    public static bool Flag(JsonElement json) =>
        json.ValueKind is JsonValueKind.True or JsonValueKind.False ? json.GetBoolean() : throw Wrong(json, Tr("true or false"));

    /// <summary>"name" or ["name", "name"].</summary>
    public static IReadOnlyList<string> Names(JsonElement json) =>
        json.ValueKind == JsonValueKind.Array ? [.. json.EnumerateArray().Select(Text)] : [Text(json)];

    /// <summary>"name" (one piece) or { "name": amount }.</summary>
    public static IReadOnlyDictionary<string, int> Amounts(JsonElement json)
    {
        var amounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (json.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in json.EnumerateObject())
            {
                amounts[property.Name] = Number(property.Value);
            }
        }
        else
        {
            foreach (string name in Names(json))
            {
                amounts[name] = 1;
            }
        }

        return amounts;
    }

    /// <summary>Like <see cref="Amounts"/>, but negative and zero amounts are an error.</summary>
    public static IReadOnlyDictionary<string, int> Items(JsonElement json)
    {
        IReadOnlyDictionary<string, int> items = Amounts(json);
        return items.Values.All(amount => amount > 0) ? items : throw new JsonException(Tr("the amount of an item must be greater than zero"));
    }

    /// <summary>A number or range is about the empty name, so the speaker; { "name": range } gives names.</summary>
    public static IReadOnlyDictionary<string, ValueRange> Ranges(JsonElement json)
    {
        var ranges = new Dictionary<string, ValueRange>(StringComparer.OrdinalIgnoreCase);
        bool isSingle = json.ValueKind == JsonValueKind.Number
            || Properties(json).All(property => property.Name.ToLowerInvariant() is "min" or "max");
        if (isSingle)
        {
            ranges[""] = ValueRange.Read(json);
            return ranges;
        }

        foreach (JsonProperty property in json.EnumerateObject())
        {
            ranges[property.Name] = ValueRange.Read(property.Value);
        }

        return ranges;
    }

    public static T Choice<T>(string name)
        where T : struct, Enum =>
        Enum.TryParse(name, ignoreCase: true, out T value) && Enum.IsDefined(value)
            ? value
            : throw new JsonException(Tr($"there is no '{name}'; to choose from: {string.Join(", ", Enum.GetNames<T>()).ToLowerInvariant()}"));

    public static JsonException Wrong(JsonElement json, string expected) =>
        new(Tr($"{expected} is expected here, but there is: {json.GetRawText()}"));

    /// <summary>Runs the reading of one rule and adds its name to an error.</summary>
    public static T Within<T>(string rule, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidOperationException)
        {
            throw new JsonException(Tr($"'{rule}': {error.Message}"), error);
        }
    }

    public static JsonException Unknown(string what, string name, IEnumerable<string> known) =>
        new(Tr($"there is no {what} '{name}'{RuleCatalog.Hint(name, known)}. List: docs/dialogi-i-npc.md"));
}
