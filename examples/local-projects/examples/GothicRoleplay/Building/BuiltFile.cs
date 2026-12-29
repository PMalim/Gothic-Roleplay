using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Panel.Content;

namespace GothicRoleplay.Building;

/// <summary>Writes one object into the text of built.json and leaves the rest as it was.</summary>
internal static class BuiltFile
{
    private const string Section = "things";

    /// <param name="thing">Null removes it.</param>
    public static string Write(string? text, string id, BuiltThing? thing)
    {
        string before = text ?? "{}\n";
        JsonObject root = JsonNode.Parse(before, documentOptions: Json.DocumentOptions)!.AsObject();
        var things = (JsonObject?)root[Section]?.DeepClone() ?? [];
        things.Remove(id);
        if (thing is not null)
        {
            things[id] = JsonSerializer.SerializeToNode(thing, Json.Options);
        }

        root[Section] = things;
        return JsonMerge.Apply(before, root);
    }

    /// <summary>E.g. bench_3_oc-2: the first number nobody has.</summary>
    public static string FreeId(string model, Func<string, bool> isTaken)
    {
        string name = Path.GetFileNameWithoutExtension(model).ToLowerInvariant();
        return Enumerable.Range(1, int.MaxValue - 1).Select(number => $"{name}-{number}").First(id => !isTaken(id));
    }
}
