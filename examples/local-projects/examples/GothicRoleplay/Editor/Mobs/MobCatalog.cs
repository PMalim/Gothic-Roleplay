using System.Text.Json.Nodes;
using GothicRoleplay.Characters;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Editor.Mobs;

/// <summary>What the mob tool of the editor can place: animals and monsters from npcs/ and ready fight schemes.</summary>
public static class MobCatalog
{
    private const string Horse = "HORSE";

    public static JsonObject Build(BehaviorContent content) => new()
    {
        ["kinds"] = new JsonArray([.. content.Khorinis.Residents
            .Where(resident => resident.IsBeast && !resident.Instance.Contains(Horse, StringComparison.OrdinalIgnoreCase))
            .OrderBy(resident => resident.Name, StringComparer.CurrentCulture)
            .Select(resident => (JsonNode)new JsonObject
            {
                ["id"] = resident.Key,
                ["name"] = resident.Name,
                ["instance"] = resident.Instance,
                ["health"] = resident.Health,
                ["strength"] = resident.Strength,
                ["scheme"] = string.Join(", ", resident.Behaviors.Select(behavior => CharacterTree.NameOf(behavior, content.Blocks))),
            })]),
        ["schemes"] = new JsonArray([.. content.Blocks.Blocks
            .Where(block => block.Value.Kind == BehaviorKind.Mob)
            .Select(block => (JsonNode)new JsonObject { ["id"] = block.Key, ["name"] = block.Value.Name, ["about"] = block.Value.About })]),
    };
}
