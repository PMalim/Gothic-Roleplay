using System.Text;
using System.Text.Json.Nodes;

namespace GothicRoleplay.Panel.Content;

/// <summary>
/// Puts new values into a JSON text and touches only what changed: comments and the layout of the author stay.
/// </summary>
internal sealed class JsonMerge
{
    private sealed record Patch(int Start, int End, string Value);

    private readonly string text;
    private readonly List<Patch> patches = [];

    private JsonMerge(string text) => this.text = text;

    public static string Apply(string text, JsonNode wanted)
    {
        string lines = text.ReplaceLineEndings("\n");
        JsonNode? current = Parse(lines);
        var merge = new JsonMerge(lines);
        merge.Change(JsonSpanReader.Read(lines), current, wanted);
        string result = merge.Result();
        // A safety net: whatever happens to the layout, the content has to be right.
        return JsonNode.DeepEquals(TryParse(result), wanted) ? result : JsonLayout.Write(wanted, "") + "\n";
    }

    private static JsonNode? Parse(string text) => JsonNode.Parse(text, documentOptions: Json.DocumentOptions);

    private static JsonNode? TryParse(string text)
    {
        try
        {
            return Parse(text);
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or ArgumentException)
        {
            return null;
        }
    }

    private void Change(JsonSpan span, JsonNode? current, JsonNode? wanted)
    {
        if (JsonNode.DeepEquals(current, wanted))
        {
            return;
        }

        if (span.IsObject && wanted is JsonObject fields && fields.Count > 0 && span.Members.Count > 0)
        {
            ChangeObject(span, current!.AsObject(), fields);
        }
        else if (span.IsArray && wanted is JsonArray items && items.Count > 0 && span.Members.Count > 0)
        {
            ChangeArray(span, current!.AsArray(), items);
        }
        else
        {
            patches.Add(new Patch(span.Start, span.End, JsonLayout.Write(wanted, IndentAt(span.Start))));
        }
    }

    private void ChangeObject(JsonSpan span, JsonObject current, JsonObject wanted)
    {
        var added = new Queue<KeyValuePair<string, JsonNode?>>(wanted.Where(field => !current.ContainsKey(field.Key)));
        var removed = new HashSet<JsonMember>();
        foreach (JsonMember member in span.Members)
        {
            if (wanted.TryGetPropertyValue(member.Name, out JsonNode? value))
            {
                Change(member.Value, current[member.Name], value);
            }
            else if (added.TryDequeue(out KeyValuePair<string, JsonNode?> renamed))
            {
                // One field away and one more: most likely a new name, so it keeps the place.
                patches.Add(new Patch(member.Start, member.Value.End, Field(renamed, IndentAt(member.Start))));
            }
            else
            {
                removed.Add(member);
            }
        }

        Remove(span, removed);
        Append(span, [.. added], Field);
    }

    private void ChangeArray(JsonSpan span, JsonArray current, JsonArray wanted)
    {
        int prefix = 0;
        while (prefix < Math.Min(current.Count, wanted.Count) && JsonNode.DeepEquals(current[prefix], wanted[prefix]))
        {
            prefix++;
        }

        int suffix = 0;
        while (suffix < Math.Min(current.Count, wanted.Count) - prefix && JsonNode.DeepEquals(current[^(suffix + 1)], wanted[^(suffix + 1)]))
        {
            suffix++;
        }

        int shared = Math.Min(current.Count, wanted.Count) - prefix - suffix;
        for (int i = prefix; i < prefix + shared; i++)
        {
            Change(span.Members[i].Value, current[i], wanted[i]);
        }

        Remove(span, [.. span.Members.Skip(prefix + shared).Take(current.Count - prefix - shared - suffix)]);
        JsonNode?[] extra = [.. wanted.Skip(prefix + shared).Take(wanted.Count - prefix - shared - suffix)];
        if (suffix == 0)
        {
            Append(span, extra, JsonLayout.Write);
        }
        else if (extra.Length > 0)
        {
            int before = span.Members[prefix + shared].Start;
            string indent = IndentAt(before);
            string gap = IsInline(span) ? ", " : $",\n{indent}";
            patches.Add(new Patch(before, before, string.Concat(extra.Select(item => JsonLayout.Write(item, indent) + gap))));
        }
    }

    private void Append<T>(JsonSpan span, IReadOnlyList<T> added, Func<T, string, string> write)
    {
        if (added.Count == 0)
        {
            return;
        }

        JsonMember last = span.Members[^1];
        string indent = IndentAt(last.Start);
        string gap = IsInline(span) ? " " : $"\n{indent}";
        string values = string.Join("," + gap, added.Select(item => write(item, indent)));
        patches.Add(last.Comma < 0
            ? new Patch(last.Value.End, last.Value.End, $",{gap}{values}")
            : new Patch(last.Comma + 1, last.Comma + 1, gap + values));
    }

    private void Remove(JsonSpan span, HashSet<JsonMember> removed)
    {
        for (int first = 0; first < span.Members.Count; first++)
        {
            if (!removed.Contains(span.Members[first]))
            {
                continue;
            }

            int last = first;
            while (last + 1 < span.Members.Count && removed.Contains(span.Members[last + 1]))
            {
                last++;
            }

            if (last + 1 < span.Members.Count)
            {
                patches.Add(new Patch(span.Members[first].Start, span.Members[last + 1].Start, ""));
            }
            else
            {
                // Never all of them: an empty container is written anew. Without the comma that led to the removed ones.
                patches.Add(new Patch(span.Members[first - 1].Comma, span.Members[last].Value.End, ""));
            }

            first = last;
        }
    }

    private string Result()
    {
        var result = new StringBuilder();
        int copied = 0;
        foreach (Patch patch in patches.OrderBy(patch => patch.Start).ThenBy(patch => patch.End))
        {
            if (patch.Start < copied)
            {
                return "";
            }

            result.Append(text, copied, patch.Start - copied).Append(patch.Value);
            copied = patch.End;
        }

        return result.Append(text, copied, text.Length - copied).ToString();
    }

    private bool IsInline(JsonSpan span) => text.IndexOf('\n', span.Start, span.End - span.Start) < 0;

    /// <summary>Indent of the line this character stands in.</summary>
    private string IndentAt(int position)
    {
        int line = position == 0 ? 0 : text.LastIndexOf('\n', position - 1) + 1;
        int end = line;
        while (end < text.Length && text[end] is ' ' or '\t')
        {
            end++;
        }

        return text[line..end];
    }

    private static string Field(KeyValuePair<string, JsonNode?> field, string indent) =>
        $"{JsonLayout.Quote(field.Key)}: {JsonLayout.Write(field.Value, indent)}";
}
