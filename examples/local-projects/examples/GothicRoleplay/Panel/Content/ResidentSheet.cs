using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Panel.Content;

/// <summary>A resident in the same form as a character from npcs/, so the page has one form for both.</summary>
internal static class ResidentSheet
{
    private const int DayMinutes = 1440;
    private static readonly JsonSerializerOptions Steps = new(Json.Options) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static JsonObject Write(Resident resident) => new()
    {
        ["name"] = resident.Name,
        ["label"] = resident.Label,
        ["faction"] = resident.Faction,
        ["profession"] = resident.Profession,
        ["behaviors"] = Compact(JsonSerializer.SerializeToNode(resident.Behaviors, Json.Options)),
        ["health"] = resident.Health,
        ["strength"] = resident.Strength,
        ["skill"] = resident.Skill,
        ["fight"] = resident.Fight.ToString(),
        ["melee"] = resident.Melee ?? "",
        ["armor"] = resident.Armor ?? "",
        ["day"] = new JsonArray([.. resident.Day.Select(Write)]),
    };

    /// <summary>Only what differs from the original of the game.</summary>
    public static JsonObject Difference(JsonObject original, JsonObject wanted) =>
        new(wanted
            .Where(field => !JsonNode.DeepEquals(field.Value, original[field.Key]))
            .Select(field => KeyValuePair.Create(field.Key, field.Value?.DeepClone())));

    /// <summary>The same field names as in the files: in lower case.</summary>
    private static JsonNode? Compact(JsonNode? node) => node switch
    {
        JsonArray list => new JsonArray([.. list.Select(item => Compact(item?.DeepClone()))]),
        JsonObject fields => new JsonObject(fields.Select(field => KeyValuePair.Create(JsonNamingPolicy.CamelCase.ConvertName(field.Key), Compact(field.Value?.DeepClone())))),
        _ => node,
    };

    private static JsonNode Write(ResidentTask task) => new JsonObject
    {
        ["from"] = Hour(task.From % DayMinutes),
        ["to"] = Hour(task.To % DayMinutes == 0 ? DayMinutes : task.To % DayMinutes),
        ["do"] = JsonSerializer.SerializeToNode(task.Do, Steps),
        ["x"] = MathF.Round(task.X),
        ["y"] = MathF.Round(task.Y),
        ["z"] = MathF.Round(task.Z),
        ["angle"] = MathF.Round(task.Angle),
    };

    private static string Hour(int minute) => $"{minute / 60:00}:{minute % 60:00}";
}
