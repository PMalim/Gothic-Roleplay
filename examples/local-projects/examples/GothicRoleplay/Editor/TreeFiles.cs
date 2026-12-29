using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GothicRoleplay.Editor;

/// <summary>
/// Saves one tree in a <c>behaviors/trees/*.json</c> file without touching the rest (comments and formatting of other trees
/// stay): replaces only the value "name" in the object "trees", or adds a new tree at the end.
/// </summary>
public static class TreeFiles
{
    private static readonly JsonReaderOptions ReaderOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static string Upsert(string fileText, string treeName, JsonNode tree)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(fileText.TrimStart('\uFEFF'));
        var reader = new Utf8JsonReader(bytes, ReaderOptions);
        long treesEnd = -1, valueStart = -1, valueEnd = -1;
        bool treesHasEntries = false;
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) throw new InvalidDataException(Tr("a tree file must be an object { 'trees': { ... } }."));
        while (reader.Read() && reader.CurrentDepth >= 1)
        {
            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1) continue;
            if (!reader.ValueTextEquals("trees")) { reader.Read(); reader.Skip(); continue; }
            reader.Read();
            if (reader.TokenType != JsonTokenType.StartObject) throw new InvalidDataException(Tr("'trees' must be an object."));
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                // Property name at depth 2, then its value.
                treesHasEntries = true;
                bool match = reader.GetString() is { } key && key.Equals(treeName, StringComparison.OrdinalIgnoreCase);
                reader.Read();
                long start = reader.TokenStartIndex;
                reader.Skip();
                if (match) { valueStart = start; valueEnd = reader.BytesConsumed; }
            }
            treesEnd = reader.TokenStartIndex; // the '}' of "trees"
            break;
        }
        if (treesEnd < 0) throw new InvalidDataException(Tr("the file has no object 'trees'."));
        string text = Encoding.UTF8.GetString(bytes);
        int ToChar(long byteIndex) => Encoding.UTF8.GetCharCount(bytes, 0, (int)byteIndex);
        if (valueStart >= 0)
        {
            int from = ToChar(valueStart), to = ToChar(valueEnd);
            return text[..from] + EditorDocs.FormatForFile(tree, 4) + text[to..];
        }
        // New tree: after the last entry (skip back over whitespace before the closing brace).
        int close = ToChar(treesEnd);
        int end = close;
        while (end > 0 && char.IsWhiteSpace(text[end - 1])) end--;
        bool trailingComma = end > 0 && text[end - 1] == ',';
        string entry = (treesHasEntries && !trailingComma ? "," : "") + "\n    " + JsonSerializer.Serialize(treeName) + ": " + EditorDocs.FormatForFile(tree, 4) + "\n  ";
        return text[..end] + entry + text[close..];
    }

    public const string NewFileText = "{\n  // Trees saved from the editor in the game (F4). They can be moved to other files.\n  \"trees\": {\n  }\n}\n";
}
