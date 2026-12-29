using System.Text.Json;
using System.Text.Json.Serialization;

namespace GothicRoleplay.Dialogues;

/// <summary>A line of an NPC: one text, or a list a random one is taken from.</summary>
[JsonConverter(typeof(DialogueLinesConverter))]
public sealed class DialogueLines(IReadOnlyList<string> lines)
{
    public static readonly DialogueLines None = new([]);

    public bool IsEmpty => lines.Count == 0;

    public IReadOnlyList<string> All => lines;

    public string First => IsEmpty ? "" : lines[0];

    public string Pick(Random random) => IsEmpty ? "" : lines[random.Next(lines.Count)];

    private sealed class DialogueLinesConverter : JsonConverter<DialogueLines>
    {
        public override DialogueLines Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            new(Rules.RuleJson.Names(JsonElement.ParseValue(ref reader)));

        public override void Write(Utf8JsonWriter writer, DialogueLines value, JsonSerializerOptions options) =>
            throw new NotSupportedException("Dialogue lines are never written.");
    }
}
