using System.Text.Json.Nodes;

namespace GothicRoleplay.Storage;

/// <summary>
/// Every profession used to have its own copy of six blocks ("defend-farmer"), and two trees did the same twice. What was
/// changed in the panel then gets the present names here, together with the lines typed there.
/// </summary>
internal static class OldBlocks
{
    private static readonly Dictionary<string, string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["defend"] = "defend",
        ["answer"] = "talk",
        ["shun"] = "shun",
        ["warn"] = "warn",
        ["greet"] = "greet",
        ["day"] = "day",
    };

    private static readonly Dictionary<string, string> Blocks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["defend-farm"] = "defend",
        ["warn-farm"] = "warn",
        ["wave-greeting"] = "greet",
    };

    private static readonly Dictionary<string, string> Trees = new(StringComparer.OrdinalIgnoreCase)
    {
        ["farm.defend"] = "world.defend",
        ["farm.talk"] = "world.talk",
        ["farm.shun"] = "world.shun",
        ["social.greet"] = "world.greet",
        ["social.warn-armed"] = "world.warn",
    };

    /// <summary>Lines had one name in two trees.</summary>
    private static readonly Dictionary<string, string> Lines = new(StringComparer.OrdinalIgnoreCase)
    {
        ["warn"] = "warnLines",
        ["greet"] = "greetLines",
        ["world.warn"] = "warnLines",
        ["world.greet"] = "greetLines",
    };

    /// <returns>Null when the name is a present one.</returns>
    public static string? NewName(string block)
    {
        if (Blocks.TryGetValue(block, out string? renamed))
        {
            return renamed;
        }

        return ProfessionIn(block) is not null ? Actions[block[..block.IndexOf('-')]] : null;
    }

    public static bool RenameIn(JsonNode? node)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                hasChanged |= RenameIn(item);
            }
        }
        else if (node is JsonObject fields)
        {
            hasChanged |= GiveProfession(fields);
            foreach ((string name, JsonNode? value) in fields.ToArray())
            {
                hasChanged |= Rename(fields, name, value, "block", NewName) || Rename(fields, name, value, "tree", Trees.GetValueOrDefault) || RenameIn(value);
            }
        }

        return hasChanged;
    }

    /// <summary>The profession used to be in the names of blocks only, and now the lines depend on it.</summary>
    private static bool GiveProfession(JsonObject person)
    {
        if (person["behaviors"] is not JsonArray behaviors || person["name"] is null || person["profession"]?.ToString() is { Length: > 0 })
        {
            return false;
        }

        string? profession = behaviors.OfType<JsonObject>().Select(behavior => ProfessionIn(behavior["block"]?.ToString() ?? "")).FirstOrDefault(found => found is not null);
        if (profession is null)
        {
            return false;
        }

        person["profession"] = profession;
        return true;
    }

    private static string? ProfessionIn(string block) =>
        block.Split('-', 2) is [var action, var profession] && Actions.ContainsKey(action) ? OldProfessions.NewName(profession) : null;

    private static bool Rename(JsonObject fields, string name, JsonNode? value, string wanted, Func<string, string?> newName)
    {
        if (!name.Equals(wanted, StringComparison.OrdinalIgnoreCase) || value is not JsonValue || newName(value.ToString()) is not { } renamed)
        {
            return false;
        }

        fields[name] = renamed;
        if (Lines.TryGetValue(renamed, out string? lines) && fields["with"] is JsonObject with && with["lines"] is { } said)
        {
            with.Remove("lines");
            with[lines] = said;
        }

        return true;
    }
}
