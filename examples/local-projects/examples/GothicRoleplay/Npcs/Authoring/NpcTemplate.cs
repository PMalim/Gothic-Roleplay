using System.Globalization;
using System.Text.Json;
using GothicOnline.Api;

namespace GothicRoleplay.Npcs.Authoring;

/// <summary>The place and look a new character starts from.</summary>
public sealed record NpcDraft(string Name, string Faction, PlayerVisual Look, string? Melee, string? Armor, Position Position, float Angle);

/// <summary>The starting file of a new character: works at once, and its comments tell what to change.</summary>
public static class NpcTemplate
{
    public static string Write(string id, NpcDraft draft) => $$"""
        {
          // Saving the file works at once, without a restart. Conversations are added in the panel, on the Dialogues tab.
          "$schema": "../npc.schema.json",
          "name": {{Text(draft.Name)}},
          "label": {{Text(Tr("Wanderer"))}},
          "faction": {{Text(draft.Faction)}},
          "profession": "VLK",

          // What the character does, the most important first. Ready blocks are in blocks.json; own behaviours are added in the panel.
          "behaviors": [
            { "block": "NPC_AI_DEFEND" }, { "block": "NPC_AI_SHEATHE_WEAPON" }, { "block": "NPC_AI_CONVERSE" }, { "block": "NPC_AI_RESCUE" },
            { "block": "NPC_AI_TALK" }, { "block": "NPC_AI_SHUN" }, { "block": "NPC_AI_WARN" }, { "block": "NPC_AI_GREET" }, { "block": "NPC_AI_DAY" }
          ],

          // Instead of body, skin, head and face there can be "like": "BAU_950_LOBART", the look of a character from the game.
          "look": { "body": {{Text(draft.Look.BodyModel)}}, "skin": {{draft.Look.BodyTxt}}, "head": {{Text(draft.Look.HeadModel)}}, "face": {{draft.Look.HeadTxt}} },
          "melee": {{Text(draft.Melee ?? "")}},
          "armor": {{Text(draft.Armor ?? "")}},
          "health": 200,
          "strength": 40,
          "skill": 30,

          // The day. The command /create here <id> writes a new place in.
          "day": [
            { "from": "00:00", "to": "24:00", "do": [{ "pose": "S_LGUARD" }], "x": {{Number(draft.Position.X)}}, "y": {{Number(draft.Position.Y)}}, "z": {{Number(draft.Position.Z)}}, "angle": {{Number(draft.Angle)}} }
          ]
        }

        """;

    private static string Text(string text) => JsonSerializer.Serialize(text, Json.Options);

    private static string Number(float value) => MathF.Round(value).ToString("0", CultureInfo.InvariantCulture);
}
