using System.Text.Json;

namespace GothicRoleplay.Rules;

/// <summary>A number in a requirement: "20" is at least 20, and { "min": 5, "max": 10 } gives both limits.</summary>
public readonly record struct ValueRange(int Minimum, int Maximum)
{
    public bool Contains(int value) => value >= Minimum && value <= Maximum;

    public static ValueRange Read(JsonElement json)
    {
        if (json.ValueKind == JsonValueKind.Number)
        {
            return new ValueRange(json.GetInt32(), int.MaxValue);
        }

        int minimum = int.MinValue;
        int maximum = int.MaxValue;
        foreach (JsonProperty property in RuleJson.Properties(json))
        {
            switch (property.Name.ToLowerInvariant())
            {
                case "min":
                    minimum = property.Value.GetInt32();
                    break;
                case "max":
                    maximum = property.Value.GetInt32();
                    break;
                default:
                    throw new JsonException(Tr($"a range only has 'min' and 'max', not '{property.Name}'"));
            }
        }

        return new ValueRange(minimum, maximum);
    }
}
