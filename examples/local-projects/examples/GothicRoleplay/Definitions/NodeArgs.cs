using System.Globalization;
using System.Text.Json;

namespace GothicRoleplay.Definitions;

/// <summary>
/// Parameters of one JSON node with typed reading and checks: a missing required parameter, a wrong type or an unused one (a
/// typo such as "durtion") stops loading with the exact path to the node. A value "$name" is a parameter of a subtree (see
/// <c>Use</c>, "with"), e.g. <c>"place": "$work"</c>.
/// </summary>
public sealed class NodeArgs
{
    private readonly NodeDefinition definition;
    private readonly IReadOnlyDictionary<string, JsonElement> scope;
    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    public NodeArgs(NodeDefinition definition, IReadOnlyDictionary<string, JsonElement> scope)
    {
        this.definition = definition;
        this.scope = scope;
    }

    public string Path => definition.Path;
    public IReadOnlyDictionary<string, JsonElement> Scope => scope;

    public bool Has(string key) => definition.Args.ContainsKey(key);

    /// <summary>The raw value after the "$..." parameters are put in; null when it is missing.</summary>
    public JsonElement? Raw(string key)
    {
        used.Add(key);
        if (!definition.Args.TryGetValue(key, out JsonElement value)) return null;
        return Resolve(value, key);
    }

    private JsonElement Resolve(JsonElement value, string key)
    {
        for (int depth = 0; depth < 8 && value.ValueKind == JsonValueKind.String && value.GetString() is ['$', .. string parameter]; depth++)
        {
            if (!scope.TryGetValue(parameter, out JsonElement bound))
                throw MissingParameter(Tr($"the parameter '{key}' refers to ${parameter}, which was not given (available: {Available()})."));
            value = bound;
        }
        return value;
    }

    private string Available() => scope.Count == 0 ? Tr("none") : string.Join(", ", scope.Keys.Select(k => "$" + k));

    public TreeDefinitionException Error(string message) => new(definition.Path, message);

    public TreeDefinitionException MissingParameter(string message) => new(definition.Path, message) { IsMissingParameter = true };

    public string Text(string key, string? fallback = null)
    {
        JsonElement? value = Raw(key);
        if (value is null) return fallback ?? throw Error(Tr($"the required parameter '{key}' is missing."));
        return value.Value.ValueKind switch
        {
            JsonValueKind.String => value.Value.GetString()!,
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.Value.GetRawText(),
            _ => throw Error(Tr($"'{key}' must be text.")),
        };
    }

    public string? OptionalText(string key)
    {
        if (Has(key)) return Text(key);
        used.Add(key);
        return null;
    }

    public double Number(string key, double? fallback = null)
    {
        JsonElement? value = Raw(key);
        if (value is null) return fallback ?? throw Error(Tr($"the required parameter '{key}' is missing."));
        if (value.Value.ValueKind == JsonValueKind.Number) return value.Value.GetDouble();
        if (value.Value.ValueKind == JsonValueKind.String && double.TryParse(value.Value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)) return parsed;
        throw Error(Tr($"'{key}' must be a number."));
    }

    public int Int(string key, int? fallback = null) => (int)Math.Round(Number(key, fallback));

    public bool Bool(string key, bool fallback)
    {
        JsonElement? value = Raw(key);
        if (value is null) return fallback;
        return value.Value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw Error(Tr($"'{key}' must be true or false.")),
        };
    }

    public TimeSpan Seconds(string key, double? fallback = null) => TimeSpan.FromSeconds(Number(key, fallback));

    /// <summary>A range: a number (min = max) or an array [min, max].</summary>
    public (double Min, double Max) Range(string key, (double, double)? fallback = null)
    {
        JsonElement? value = Raw(key);
        if (value is null) return fallback ?? throw Error(Tr($"the required parameter '{key}' is missing."));
        if (value.Value.ValueKind == JsonValueKind.Number) { double v = value.Value.GetDouble(); return (v, v); }
        if (value.Value.ValueKind == JsonValueKind.Array && value.Value.GetArrayLength() == 2
            && value.Value[0].ValueKind == JsonValueKind.Number && value.Value[1].ValueKind == JsonValueKind.Number)
        {
            double a = value.Value[0].GetDouble(), b = value.Value[1].GetDouble();
            return (Math.Min(a, b), Math.Max(a, b));
        }
        throw Error(Tr($"'{key}' must be a number or a pair [min, max]."));
    }

    public (TimeSpan Min, TimeSpan Max) SecondsRange(string key, (double, double)? fallback = null)
    {
        (double min, double max) = Range(key, fallback);
        return (TimeSpan.FromSeconds(min), TimeSpan.FromSeconds(max));
    }

    /// <summary>A list of texts: a single text or an array.</summary>
    public IReadOnlyList<string> TextList(string key, IReadOnlyList<string>? fallback = null)
    {
        JsonElement? value = Raw(key);
        if (value is null) return fallback ?? throw Error(Tr($"the required parameter '{key}' is missing."));
        if (value.Value.ValueKind == JsonValueKind.String) return [value.Value.GetString()!];
        if (value.Value.ValueKind != JsonValueKind.Array) throw Error(Tr($"'{key}' must be text or an array of texts."));
        var list = new List<string>();
        foreach (JsonElement item in value.Value.EnumerateArray())
        {
            JsonElement resolved = Resolve(item, key);
            if (resolved.ValueKind != JsonValueKind.String) throw Error(Tr($"'{key}' can only contain texts."));
            list.Add(resolved.GetString()!);
        }
        return list;
    }

    public IReadOnlyList<double>? NumberList(string key)
    {
        JsonElement? value = Raw(key);
        if (value is null) return null;
        if (value.Value.ValueKind != JsonValueKind.Array) throw Error(Tr($"'{key}' must be an array of numbers."));
        return [.. value.Value.EnumerateArray().Select(item => item.ValueKind == JsonValueKind.Number ? item.GetDouble() : throw Error(Tr($"'{key}' can only contain numbers.")))];
    }

    public T Enum<T>(string key, T fallback) where T : struct, Enum
    {
        if (!Has(key)) { used.Add(key); return fallback; }
        string text = Text(key);
        return System.Enum.TryParse(text, ignoreCase: true, out T result) && System.Enum.IsDefined(result)
            ? result
            : throw Error(Tr($"'{key}': unknown value '{text}' (allowed: {string.Join(", ", System.Enum.GetNames<T>())})."));
    }

    /// <summary>A simple value (number, text, bool) to compare or to write to the blackboard.</summary>
    public object? Value(string key)
    {
        JsonElement? value = Raw(key);
        return value?.ValueKind switch
        {
            null or JsonValueKind.Null => null,
            JsonValueKind.Number => value.Value.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => value.Value.GetString(),
            _ => throw Error(Tr($"'{key}' must be a number, text or true/false.")),
        };
    }

    /// <summary>Stops loading when the node has parameters nothing has read (typos).</summary>
    public void EnsureAllUsed()
    {
        string[] unknown = [.. definition.Args.Keys.Where(key => !used.Contains(key))];
        if (unknown.Length > 0)
            throw Error(Tr($"unknown parameters: {string.Join(", ", unknown)}") + (used.Count > 0 ? Tr($" (this node knows: {string.Join(", ", used)}).") : Tr(" (this node has no parameters).")));
    }
}
