using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Characters;

namespace GothicRoleplay.Storage;

/// <summary>Archetypes and professions from before the present names.</summary>
public static partial class ContentUpgrade
{
    private static bool ReplaceArchetypes(JsonNode? node, bool isRule)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                hasChanged |= ReplaceArchetypes(item, isRule);
            }
        }
        else if (node is JsonObject fields && fields.FirstOrDefault(field => field.Key.Equals("archetype", StringComparison.OrdinalIgnoreCase)) is { Key: { } name, Value: { } archetype })
        {
            string profession = OldProfessions.NewName(archetype.ToString()) ?? CommonProfession;
            fields.Remove(name);
            fields[Like(name, "profession")] = profession;
            if (!isRule)
            {
                fields[Like(name, "behaviors")] = new JsonArray([.. BlockBook.Everyday.Select(block => (JsonNode)new JsonObject { [Like(name, "block")] = block })]);
            }

            hasChanged = true;
        }

        return hasChanged;
    }

    private static bool RenameProfessions(JsonNode? node)
    {
        bool hasChanged = false;
        if (node is JsonArray list)
        {
            foreach (JsonNode? item in list)
            {
                hasChanged |= RenameProfessions(item);
            }
        }
        else if (node is JsonObject fields && fields.FirstOrDefault(field => field.Key.Equals("profession", StringComparison.OrdinalIgnoreCase)) is { Key: { } name, Value: { } profession }
            && OldProfessions.NewName(profession.ToString()) is { } renamed)
        {
            fields[name] = renamed;
            hasChanged = true;
        }

        return hasChanged;
    }

    /// <summary>Several old archetypes became one profession, so a name is kept once.</summary>
    private static bool RenamePeople(JsonArray people)
    {
        string[] before = [.. people.Select(who => who?.ToString() ?? "")];
        string[] after = [.. before.SelectMany(PresentNames).Distinct(StringComparer.OrdinalIgnoreCase)];
        if (after.SequenceEqual(before))
        {
            return false;
        }

        people.Clear();
        foreach (string who in after)
        {
            people.Add(who);
        }

        return true;
    }

    private static IEnumerable<string> PresentNames(string who) =>
        Keys.TryGetValue(who, out string? key) ? [key] : OldProfessions.Everybody(who).DefaultIfEmpty(who);

    private static string? NewName(JsonNode? node, bool canBeProfession)
    {
        if (node is not JsonValue value || !value.TryGetValue(out string? text))
        {
            return null;
        }

        string? renamed = Keys.GetValueOrDefault(text) ?? (canBeProfession ? OldProfessions.NewName(text) : null);
        return renamed == text ? null : renamed;
    }
}
