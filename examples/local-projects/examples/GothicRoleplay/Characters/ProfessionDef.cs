using System.Text.Json;
using System.Text.Json.Serialization;

namespace GothicRoleplay.Characters;

/// <summary>
/// blocks.json, professions: what everybody of one profession says. The id is a prefix of instances from the game, e.g. BAU.
/// A block or a character can have its own lines instead.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ProfessionDef
{
    public string Name { get; init; } = "";

    /// <summary>Parameters of trees: "talkLines" → a list of texts.</summary>
    public Dictionary<string, JsonElement> With { get; init; } = [];
}
