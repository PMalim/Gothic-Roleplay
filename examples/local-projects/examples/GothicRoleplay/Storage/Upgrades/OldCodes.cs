using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace GothicRoleplay.Storage;

/// <summary>
/// Things had working names, half of them Polish ("lobart-gleba-tak"). Now they are codes with a prefix, as in the game
/// (DIA_LOBART_SOIL_YES). The table is in old-codes.json: kind → old name → code. Rows of the database got the codes in
/// the migration 018; here the codes reach the insides of what was changed in the panel.
/// </summary>
internal static partial class OldCodes
{
    private const string PlaceTarget = "at:";

    private static readonly Dictionary<string, Dictionary<string, string>> Codes = Load();

    /// <summary>Field → kinds of the name in its value.</summary>
    private static readonly Dictionary<string, string[]> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["block"] = ["block"],
        ["scheme"] = ["block"],
        ["tree"] = ["tree"],
        ["faction"] = ["faction"],
        ["factions"] = ["faction"],
        ["community"] = ["faction"],
        ["owner"] = ["faction"],
        ["who"] = ["npc", "faction"],
        ["workers"] = ["npc", "faction"],
        ["target"] = ["npc", "faction"],
        ["alive"] = ["npc"],
        ["dead"] = ["npc"],
        ["horse"] = ["npc"],
        ["market"] = ["market"],
        ["after"] = ["dialogue"],
        ["dialogue"] = ["dialogue"],
        ["noDialogue"] = ["dialogue"],
        ["forgetDialogue"] = ["dialogue"],
        ["beasts"] = ["visit"],
        ["bounty"] = ["visit"],
        ["payBounty"] = ["visit"],
        ["area"] = ["area"],
        ["inside"] = ["area"],
        ["rent"] = ["room"],
        ["rents"] = ["room"],
        ["room"] = ["room"],
        ["field"] = ["field"],
        ["fact"] = ["fact"],
        ["noFact"] = ["fact"],
        ["remember"] = ["fact"],
        ["forget"] = ["fact"],
        ["learn"] = ["recipe"],
        ["recipe"] = ["recipe"],
        ["recipes"] = ["recipe"],
        ["station"] = ["station"],
        ["bonus"] = ["bonus"],
        ["guild"] = ["guild"],
        ["defaultGuild"] = ["guild"],
        ["goTo"] = ["place"],
    };

    /// <summary>Field → kinds of the names of fields inside it.</summary>
    private static readonly Dictionary<string, string[]> Tables = new(StringComparer.OrdinalIgnoreCase)
    {
        ["attitudes"] = ["faction"],
        ["allies"] = ["faction"],
        ["reputation"] = ["faction"],
        ["fine"] = ["faction"],
        ["wage"] = ["faction"],
        ["colors"] = ["faction"],
        ["tasks"] = ["dialogue"],
        ["dialogueCount"] = ["dialogue"],
        ["count"] = ["fact"],
        ["counter"] = ["fact"],
        ["affinity"] = ["npc"],
        ["score"] = ["npc"],
        ["talks"] = ["npc"],
        ["fact"] = ["fact"],
        ["noFact"] = ["fact"],
        ["remember"] = ["fact"],
        ["who"] = ["npc"],
    };

    public static bool RenameIn(JsonNode? body, EntryKey key) => RenameIn(body, key, key.Section, isTop: true);

    /// <param name="field">Name of the field the node lies in.</param>
    private static bool RenameIn(JsonNode? node, EntryKey key, string field, bool isTop)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (NewValue(list[i], key, field) is { } renamed)
                {
                    list[i] = renamed;
                    hasChanged = true;
                }
                else
                {
                    hasChanged |= RenameIn(list[i], key, field, isTop: false);
                }
            }
        }
        else if (node is JsonObject fields)
        {
            string[] kinds = KindsInside(key, field, isTop);
            foreach ((string name, JsonNode? value) in fields.ToArray())
            {
                if (NewValue(value, key, name) is { } renamed)
                {
                    fields[name] = renamed;
                    hasChanged = true;
                }
                else
                {
                    hasChanged |= RenameIn(value, key, name, isTop: false);
                }

                if (CodeOf(name, kinds) is { } code)
                {
                    int position = fields.IndexOf(name);
                    JsonNode? moved = fields[name];
                    fields.RemoveAt(position);
                    fields.Insert(position, code, moved);
                    hasChanged = true;
                }
            }
        }

        return hasChanged;
    }

    private static string[] KindsInside(EntryKey key, string field, bool isTop)
    {
        // The body of a faction is its relations: other faction → relation.
        if (isTop)
        {
            return key is { Path: "settings.json", Section: "factions" or "colors" } ? ["faction"] : [];
        }

        bool isOther = field.Equals("beasts", StringComparison.OrdinalIgnoreCase);
        return isOther && key.Path == "areas.json" ? ["visit"] : Tables.GetValueOrDefault(field, []);
    }

    private static string? NewValue(JsonNode? node, EntryKey key, string field)
    {
        if (node is not JsonValue value || !value.TryGetValue(out string? text))
        {
            return null;
        }

        if (CodeOf(text, KindsOf(key, field)) is { } code)
        {
            return code;
        }

        string renamed = MissionInText().Replace(text, name => CodeOf(name.Value, ["mission"]) ?? name.Value);
        return renamed == text ? null : renamed;
    }

    /// <summary>What is left of a mission, said in a dialogue: "Bring me {left:MIS_LOBART_TURNIPS}".</summary>
    [GeneratedRegex(@"(?<=\{left:)[^}]+")]
    private static partial Regex MissionInText();

    private static string[] KindsOf(EntryKey key, string field)
    {
        bool isTree = key.Path.StartsWith("trees/", StringComparison.Ordinal);
        return field.ToLowerInvariant() switch
        {
            "id" or "kind" when key.Path == "places.json" => ["place"],
            "animation" => key.Path is "items.json" or "crafting.json" or "gothic-items.json" or "life.json" ? ["animation"] : [],
            // In a tree the target is a key of the blackboard.
            "target" when isTree => [],
            var name when name.Contains("mission") => ["mission"],
            _ => Fields.GetValueOrDefault(field, []),
        };
    }

    /// <returns>Null when it is not an old name.</returns>
    private static string? CodeOf(string name, string[] kinds)
    {
        if (name.StartsWith(PlaceTarget, StringComparison.OrdinalIgnoreCase))
        {
            return Codes["place"].GetValueOrDefault(name[PlaceTarget.Length..]) is { } place ? PlaceTarget + place : null;
        }

        string? code = kinds.Select(kind => Codes[kind].GetValueOrDefault(name)).FirstOrDefault(found => found is not null);
        if (code is not null || !kinds.Contains("dialogue") || name.Split('/') is not [var npc, var dialogue])
        {
            return code;
        }

        // "character/dialogue": said to that character.
        string renamed = $"{Codes["npc"].GetValueOrDefault(npc, npc)}/{Codes["dialogue"].GetValueOrDefault(dialogue, dialogue)}";
        return renamed == name ? null : renamed;
    }

    private static Dictionary<string, Dictionary<string, string>> Load()
    {
        using Stream file = typeof(OldCodes).Assembly.GetManifestResourceStream("old-codes.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(file)!
            .ToDictionary(kind => kind.Key, kind => new Dictionary<string, string>(kind.Value, StringComparer.OrdinalIgnoreCase));
    }
}
