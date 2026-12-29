using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Npcs;
using GothicRoleplay.Panel.Content;

namespace GothicRoleplay.Storage;

/// <summary>Splits a JSON file into database rows and puts it together again, keeping the order.</summary>
public static class ContentLayout
{
    private static readonly JsonSerializerOptions OneLine = new() { Encoder = Json.Options.Encoder, MaxDepth = 256 };
    private static readonly string[] ListIds = ["id", "key"];

    public static IReadOnlyList<ContentEntry> Split(string path, string text)
    {
        JsonNode root = Parse(path, text);
        var entries = new List<ContentEntry>();
        void Add(string section, string id, EntryShape shape, JsonNode? body) =>
            entries.Add(new ContentEntry(new EntryKey(path, section, id), shape, entries.Count, body?.ToJsonString(OneLine) ?? "null"));

        if (path.StartsWith(NpcBook.DirectoryName + "/", StringComparison.Ordinal))
        {
            Add("", "", EntryShape.File, root);
            return entries;
        }

        foreach ((string section, JsonNode? value) in root.AsObject())
        {
            if (value is JsonObject { Count: > 0 } map && map.All(field => field.Key.Length > 0 && field.Value is JsonObject))
            {
                foreach ((string id, JsonNode? body) in map)
                {
                    Add(section, id, EntryShape.Map, body);
                }
            }
            else if (value is JsonArray { Count: > 0 } list && IdsOf(list) is { } ids)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Add(section, ids[i], EntryShape.List, list[i]);
                }
            }
            else
            {
                Add(section, "", EntryShape.Value, value);
            }
        }

        return entries;
    }

    public static string Join(IEnumerable<ContentEntry> entries)
    {
        ContentEntry[] ordered = [.. entries.OrderBy(entry => entry.Position).ThenBy(entry => entry.Key.Id, StringComparer.Ordinal)];
        if (ordered is [{ Shape: EntryShape.File } whole])
        {
            return Text(JsonNode.Parse(whole.Body)!);
        }

        var root = new JsonObject();
        foreach (IGrouping<string, ContentEntry> section in ordered.GroupBy(entry => entry.Key.Section))
        {
            // An empty section and its first item may meet when files and the database are merged.
            ContentEntry[] items = [.. section.Where(entry => entry.Shape != EntryShape.Value)];
            root[section.Key] = items switch
            {
                [] => JsonNode.Parse(section.Last().Body),
                [{ Shape: EntryShape.List }, ..] => new JsonArray([.. items.Select(item => JsonNode.Parse(item.Body))]),
                _ => new JsonObject(items.Select(item => KeyValuePair.Create(item.Key.Id, JsonNode.Parse(item.Body)))),
            };
        }

        return Text(root);
    }

    public static ContentSet Join(IReadOnlyCollection<ContentEntry> all) => new(all
        .GroupBy(entry => entry.Key.Path)
        .ToDictionary(file => file.Key, Join, StringComparer.Ordinal));

    public static IEnumerable<ContentEntry> Split(ContentSet set) => set.Paths.SelectMany(path => Split(path, set.Find(path)!));

    private static string Text(JsonNode root) => JsonLayout.Write(root, "") + "\n";

    private static JsonNode Parse(string path, string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: Json.DocumentOptions) as JsonObject
                ?? throw new InvalidDataException(Tr($"{path}: the file must be an object {{ }}."));
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            throw new InvalidDataException($"{path}: {error.Message}", error);
        }
    }

    /// <summary>Null when the elements have no different names of their own. Then the list is one row.</summary>
    private static string[]? IdsOf(JsonArray list)
    {
        foreach (string name in ListIds)
        {
            string[] ids =
            [
                .. list.OfType<JsonObject>()
                    .Select(item => item.FirstOrDefault(field => field.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value)
                    .Select(value => value is JsonValue known && known.TryGetValue(out string? id) ? id : "")
                    .Where(id => id.Length > 0)
                    .Distinct(StringComparer.Ordinal),
            ];
            if (ids.Length == list.Count)
            {
                return ids;
            }
        }

        return null;
    }
}
