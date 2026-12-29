using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay.Storage;

/// <summary>One thing from a section of a file, e.g. a mission or a recipe.</summary>
internal sealed record SectionEntry(string Path, string Id, JsonNode? Json, string Version);

/// <summary>Work on single things instead of whole files. Two people can change two recipes at once.</summary>
internal static class SectionEntries
{
    /// <summary>Things of this section. Empty id: the whole section is one value. Empty section: the whole file.</summary>
    public static IReadOnlyList<SectionEntry> Entries(this ContentStore store, string path, string section)
    {
        JsonNode? root = store.Current.Find(path) is { } text ? Parse(text) : null;
        if (section.Length == 0)
        {
            return [Describe(path, "", root)];
        }

        JsonNode? value = root?[section];
        return value switch
        {
            null => [],
            JsonObject map when map.All(field => field.Value is JsonObject) => [.. map.Select(field => Describe(path, field.Key, field.Value))],
            JsonArray { Count: > 0 } list when list.All(item => IdOf(item).Length > 0) => [.. list.Select(item => Describe(path, IdOf(item), item))],
            _ => [Describe(path, "", value)],
        };
    }

    /// <param name="id">The present id; empty: a new thing or the whole section.</param>
    /// <param name="newId">The id after saving.</param>
    /// <param name="json">Null removes.</param>
    /// <returns>Hash of the new version and remarks.</returns>
    public static async Task<SavedFile> SaveEntry(this ContentStore store, string path, string section, string id, string newId, string version, JsonNode? json)
    {
        SavedFile saved = await store.Save(path, null, text =>
        {
            string before = text ?? "{}\n";
            JsonObject root = Parse(before);
            if (section.Length == 0)
            {
                Demand(VersionOf(root), version, path);
                return JsonMerge.Apply(before, json ?? throw new PanelException(Tr("A whole file cannot be removed here.")));
            }

            Change(root, section, id, newId, version, json);
            return JsonMerge.Apply(before, root);
        }).ConfigureAwait(false);
        return saved with { Version = VersionOf(json) };
    }

    private static void Change(JsonObject root, string section, string id, string newId, string version, JsonNode? json)
    {
        JsonNode? value = root[section];
        if (newId.Length == 0 && id.Length == 0)
        {
            Demand(VersionOf(value), version, section);
            root[section] = json?.DeepClone();
            return;
        }

        if (value is JsonArray list)
        {
            JsonNode? old = list.FirstOrDefault(item => IdOf(item) == id && id.Length > 0);
            Demand(VersionOf(old), version, id);
            DemandFree(id, newId, list.Any(item => IdOf(item) == newId));
            int at = old is null ? list.Count : list.IndexOf(old);
            if (old is not null)
            {
                list.RemoveAt(at);
            }

            if (json is not null)
            {
                list.Insert(at, json.DeepClone());
            }

            return;
        }

        JsonObject map = value as JsonObject ?? [];
        Demand(VersionOf(id.Length > 0 ? map[id] : null), version, id);
        DemandFree(id, newId, map.ContainsKey(newId));
        // Rebuilt, so a renamed thing keeps its place.
        var changed = new JsonObject();
        foreach ((string key, JsonNode? item) in map)
        {
            if (key != id)
            {
                changed[key] = item?.DeepClone();
            }
            else if (json is not null)
            {
                changed[newId] = json.DeepClone();
            }
        }

        if (json is not null && !changed.ContainsKey(newId))
        {
            changed[newId] = json.DeepClone();
        }

        root[section] = changed;
    }

    private static void Demand(string current, string version, string what)
    {
        if (current != version)
        {
            throw new PanelException(Tr($"'{what}': somebody changed or removed it in the meantime. Load it again so that their changes are not lost."), 409);
        }
    }

    private static void DemandFree(string id, string newId, bool isTaken)
    {
        if (id != newId && isTaken)
        {
            throw new PanelException(Tr($"The id '{newId}' is already taken."));
        }
    }

    private static SectionEntry Describe(string path, string id, JsonNode? json) => new(path, id, json?.DeepClone(), VersionOf(json));

    private static string VersionOf(JsonNode? json) => ContentStore.VersionOf(json?.ToJsonString());

    private static string IdOf(JsonNode? item) => item is JsonObject thing && thing["id"] is JsonValue value && value.TryGetValue(out string? id) ? id : "";

    private static JsonObject Parse(string text) => JsonNode.Parse(text, documentOptions: Json.DocumentOptions)!.AsObject();
}
