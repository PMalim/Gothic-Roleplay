using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GothicRoleplay.Panel.Content;

/// <summary>Writes JSON in the style of the behaviors/ files: short things in one line, long ones split.</summary>
internal static class JsonLayout
{
    private const int LineLength = 120;
    private const string Step = "  ";
    private static readonly JsonSerializerOptions Plain = new() { Encoder = Json.Options.Encoder, MaxDepth = 256 };

    public static string Write(JsonNode? value, string indent)
    {
        string inline = Inline(value);
        if (inline.Length + indent.Length <= LineLength || value is not (JsonObject or JsonArray))
        {
            return inline;
        }

        string inner = indent + Step;
        IEnumerable<string> members = value is JsonObject item
            ? item.Select(member => $"{inner}{Quote(member.Key)}: {Write(member.Value, inner)}")
            : value.AsArray().Select(element => inner + Write(element, inner));
        (char open, char close) = value is JsonObject ? ('{', '}') : ('[', ']');
        return new StringBuilder().Append(open).Append('\n').AppendJoin(",\n", members).Append('\n').Append(indent).Append(close).ToString();
    }

    public static string Quote(string text) => JsonSerializer.Serialize(text, Plain);

    private static string Inline(JsonNode? value) => value switch
    {
        null => "null",
        JsonObject { Count: 0 } => "{}",
        JsonArray { Count: 0 } => "[]",
        JsonObject item => $"{{ {string.Join(", ", item.Select(member => $"{Quote(member.Key)}: {Inline(member.Value)}"))} }}",
        JsonArray list => $"[{string.Join(", ", list.Select(Inline))}]",
        _ => value.ToJsonString(Plain),
    };
}
