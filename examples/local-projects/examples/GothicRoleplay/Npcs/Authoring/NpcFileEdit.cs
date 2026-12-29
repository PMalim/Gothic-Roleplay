using System.Globalization;
using System.Text;
using System.Text.Json;

namespace GothicRoleplay.Npcs.Authoring;

/// <summary>Changes single numbers in the file of a character and keeps the layout and comments of the author.</summary>
public static class NpcFileEdit
{
    private sealed record Patch(int Start, int End, string Value);

    /// <summary>
    /// Writes a new place into an entry of the day; null: the entry does not have the four numbers x, y, z and angle.
    /// </summary>
    public static string? Move(string text, int task, Position position, float angle)
    {
        var values = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            ["x"] = position.X,
            ["y"] = position.Y,
            ["z"] = position.Z,
            ["angle"] = angle,
        };

        byte[] bytes = Encoding.UTF8.GetBytes(text);
        List<Patch> patches = Find(bytes, task, values);
        if (patches.Count != values.Count)
        {
            return null;
        }

        var result = new MemoryStream();
        int copied = 0;
        foreach (Patch patch in patches)
        {
            result.Write(bytes, copied, patch.Start - copied);
            result.Write(Encoding.UTF8.GetBytes(patch.Value));
            copied = patch.End;
        }

        result.Write(bytes, copied, bytes.Length - copied);
        return Encoding.UTF8.GetString(result.ToArray());
    }

    private static List<Patch> Find(byte[] bytes, int task, Dictionary<string, float> values)
    {
        var patches = new List<Patch>();
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        string property = "";
        bool isDay = false;
        int index = -1;
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.PropertyName:
                    property = reader.GetString() ?? "";
                    break;

                case JsonTokenType.StartArray when reader.CurrentDepth == 1:
                    isDay = property.Equals("day", StringComparison.OrdinalIgnoreCase);
                    break;

                case JsonTokenType.EndArray when reader.CurrentDepth == 1:
                    isDay = false;
                    break;

                case JsonTokenType.StartObject when isDay && reader.CurrentDepth == 2:
                    index++;
                    break;

                case JsonTokenType.Number when isDay && index == task && reader.CurrentDepth == 3 && values.TryGetValue(property, out float value):
                    int start = (int)reader.TokenStartIndex;
                    patches.Add(new Patch(start, start + reader.ValueSpan.Length, MathF.Round(value).ToString("0", CultureInfo.InvariantCulture)));
                    break;
            }
        }

        return patches;
    }
}
