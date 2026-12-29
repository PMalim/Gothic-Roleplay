using System.Text.Json.Nodes;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Rules.Docs;

namespace GothicRoleplay.Npcs.Authoring;

/// <summary>behaviors/npc.schema.json: hints of an editor (Visual Studio, VS Code) in character files.</summary>
public static class NpcSchema
{
    public const string FileName = "npc.schema.json";

    public static string Write() => Build().ToJsonString(Json.Options).ReplaceLineEndings("\n") + "\n";

    /// <param name="more">Additional types to put into $defs, e.g. for the forms of the panel.</param>
    public static JsonObject Build(params Type[] more)
    {
        TypeSchema schema = new TypeSchema()
            .With(typeof(DayStep), nameof(DayStep.Mob), Objects);
        JsonObject root = schema.Fields(typeof(NpcDefinition));
        foreach (Type type in more)
        {
            schema.ShapeOf(type);
        }

        root["$schema"] = "http://json-schema.org/draft-07/schema#";
        root["$defs"] = schema.Definitions;
        return root;
    }

    private static JsonObject Objects() => new() { ["enum"] = new JsonArray([.. DayThings.Objects.Keys.Select(name => (JsonNode)name)]) };
}
