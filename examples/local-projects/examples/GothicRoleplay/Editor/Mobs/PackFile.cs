using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Life;
using GothicRoleplay.Panel.Content;

namespace GothicRoleplay.Editor.Mobs;

/// <summary>Writes one pack into the text of life.json and leaves the rest of the file as it was.</summary>
internal static class PackFile
{
    private const string Section = "packs";

    /// <param name="pack">Null removes it.</param>
    public static string Write(string? text, string id, BeastPack? pack)
    {
        string before = text ?? "{}\n";
        JsonObject root = JsonNode.Parse(before, documentOptions: Json.DocumentOptions)!.AsObject();
        var packs = (JsonObject?)root[Section]?.DeepClone() ?? [];
        if (pack is null)
        {
            packs.Remove(id);
        }
        else
        {
            packs[id] = Describe(pack);
        }

        root[Section] = packs;
        return JsonMerge.Apply(before, root);
    }

    /// <summary>E.g. wolf-3: the first number nobody has.</summary>
    public static string FreeId(string who, Func<string, bool> isTaken)
    {
        string kind = who[(who.LastIndexOf(':') + 1)..].ToLowerInvariant();
        return Enumerable.Range(1, int.MaxValue - 1).Select(number => $"{kind}-{number}").First(id => !isTaken(id));
    }

    /// <summary>Without what is the same as in the character, so the file shows only what somebody chose.</summary>
    private static JsonObject Describe(BeastPack pack)
    {
        JsonObject json = JsonSerializer.SerializeToNode(pack, Json.Options)!.AsObject();
        foreach ((string field, bool isEmpty) in new[]
        {
            ("name", pack.Name.Length == 0),
            ("scheme", pack.Scheme.Length == 0),
            ("health", pack.Health == 0),
            ("strength", pack.Strength == 0),
            ("angle", pack.Angle is null),
        })
        {
            if (isEmpty)
            {
                json.Remove(field);
            }
        }

        return json;
    }
}
