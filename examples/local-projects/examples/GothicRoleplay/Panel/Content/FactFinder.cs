using System.Text.Json.Nodes;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Panel.Content;

/// <summary>
/// Facts and counters written somewhere in the content. Suggested in forms, so a typo does not break a conversation.
/// </summary>
internal static class FactFinder
{
    private static readonly string[] Makers = ["remember", "count"];

    public static IReadOnlyCollection<string> In(ContentSet content)
    {
        var facts = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in content.Paths.Where(path => path == Dialogues.DialogueBook.FileName))
        {
            Collect(JsonNode.Parse(content.Find(path)!, documentOptions: Json.DocumentOptions), facts);
        }

        return facts;
    }

    private static void Collect(JsonNode? node, SortedSet<string> facts)
    {
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                Collect(item, facts);
            }
        }

        if (node is not JsonObject map)
        {
            return;
        }

        foreach ((string name, JsonNode? value) in map)
        {
            if (Makers.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                facts.UnionWith(NamesIn(value));
            }

            Collect(value, facts);
        }
    }

    private static IEnumerable<string> NamesIn(JsonNode? value) => value switch
    {
        JsonObject map => map.Select(field => field.Key),
        JsonArray list => list.SelectMany(NamesIn),
        JsonValue text when text.TryGetValue(out string? name) => [name],
        _ => [],
    };
}
