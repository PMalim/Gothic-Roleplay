using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Characters;

namespace GothicRoleplay.Storage;

/// <summary>
/// Translates to the present form what was changed in the panel when a character still had an archetype: archetype →
/// profession and a list of blocks, former keys of Lobart's workers → present ones, names of activities → routine steps, own
/// names of professions → those of the game, copies of blocks → the shared one, and the trade of NPCs disappears, because there
/// are markets (markets.json). At the end working names become codes. An entry without old things stays unchanged.
/// </summary>
public static partial class ContentUpgrade
{
    private const string CommonProfession = "VLK";

    private static readonly JsonSerializerOptions OneLine = new() { Encoder = Json.Options.Encoder, MaxDepth = 256 };
    private static readonly JsonSerializerOptions StepNames = new(Json.Options) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = false };

    private static readonly Dictionary<string, string> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["raker:vino"] = "bau_952_vino",
        ["sweeper:maleth"] = "bau_954_maleth",
        ["cook:hilda"] = "bau_951_hilda",
    };

    /// <returns>New versions of the entries to save.</returns>
    public static IReadOnlyList<ContentEntry> Changed(IEnumerable<ContentEntry> entries) =>
        [.. entries.Select(entry => (Before: entry, After: Upgrade(entry))).Where(pair => pair.After.Body != pair.Before.Body).Select(pair => pair.After)];

    public static ContentEntry Upgrade(ContentEntry entry)
    {
        bool isCharacter = entry.Key.Path.StartsWith("npcs/", StringComparison.Ordinal)
            || entry.Key.Path is "groups.json" or "resident-edits.json" or "khorinis.json";
        bool isStory = entry.Key.Path is "dialogues.json" or "missions.json";
        bool isDay = entry.Key.Path is "routines.json" or "blocks.json";
        bool isTree = entry.Key.Path.StartsWith("trees/", StringComparison.Ordinal);
        bool isTrade = entry.Key is { Path: "settings.json", Section: "trade" };
        JsonNode? body = JsonNode.Parse(entry.Body);
        bool hasChanged = isStory && RenameIn(body);
        hasChanged |= isCharacter && ReplaceArchetypes(body, isRule: entry.Key.Path == "groups.json");
        hasChanged |= (isCharacter || isStory || isDay || isTree) && OldBlocks.RenameIn(body);
        hasChanged |= isCharacter && RenameProfessions(body);
        hasChanged |= (isCharacter || isStory || isDay) && ReplaceActivities(body);
        hasChanged |= (isCharacter || isStory || isTrade) && OldTrade.RemoveFrom(body);
        hasChanged |= OldCodes.RenameIn(body, entry.Key);
        return hasChanged ? entry with { Body = body!.ToJsonString(OneLine) } : entry;
    }

    /// <summary>
    /// A routine entry with "activity" gets steps, and the condition "activity" becomes a question what the character uses.
    /// </summary>
    private static bool ReplaceActivities(JsonNode? node)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                hasChanged |= ReplaceActivities(item);
            }
        }
        else if (node is JsonObject fields)
        {
            foreach ((string name, JsonNode? value) in fields.ToArray())
            {
                if (!name.Equals("activity", StringComparison.OrdinalIgnoreCase))
                {
                    hasChanged |= ReplaceActivities(value);
                    continue;
                }

                fields.Remove(name);
                bool isTask = fields.Any(field => field.Key.Equals("from", StringComparison.OrdinalIgnoreCase));
                fields[Like(name, isTask ? "do" : "uses")] = isTask
                    ? JsonSerializer.SerializeToNode(OldActivities.Steps(value?.ToString() ?? "") ?? [], StepNames)
                    : ThingsOf(value);
                hasChanged = true;
            }
        }

        return hasChanged;
    }

    private static JsonNode? ThingsOf(JsonNode? activities) => activities is JsonArray list
        ? new JsonArray([.. list.Select(ThingsOf)])
        : activities?.ToString() is { } name ? OldActivities.ThingOf(name) ?? name : null;

    /// <summary>khorinis.json writes field names with a capital letter.</summary>
    private static string Like(string example, string name) => char.IsUpper(example[0]) ? char.ToUpperInvariant(name[0]) + name[1..] : name;

    private static bool RenameIn(JsonNode? node)
    {
        bool hasChanged = false;
        if (node is JsonObject fields)
        {
            foreach ((string name, JsonNode? value) in fields.ToArray())
            {
                if (NewName(value, canBeProfession: name is "who" or "target") is { } renamed)
                {
                    fields[name] = renamed;
                    hasChanged = true;
                }
                else if (name is "who" or "workers" && value is JsonArray people)
                {
                    hasChanged |= RenamePeople(people);
                }
                else
                {
                    hasChanged |= RenameIn(value);
                }

                if (Keys.TryGetValue(name, out string? key))
                {
                    JsonNode? moved = fields[name];
                    fields.Remove(name);
                    fields[key] = moved;
                    hasChanged = true;
                }
            }
        }
        else if (node is JsonArray list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (NewName(list[i], canBeProfession: false) is { } renamed)
                {
                    list[i] = renamed;
                    hasChanged = true;
                }
                else
                {
                    hasChanged |= RenameIn(list[i]);
                }
            }
        }

        return hasChanged;
    }
}
