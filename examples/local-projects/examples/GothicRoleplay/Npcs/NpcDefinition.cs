using System.Text.Json.Serialization;
using GothicOnline.Api;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.Npcs;

/// <summary>
/// One file behaviors/npcs/&lt;id&gt;.json: an own character with its look and day. Its conversations are in dialogues.json.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class NpcDefinition
{
    /// <summary>Only for the editor: hints while writing.</summary>
    [JsonPropertyName("$schema")]
    public string Schema { get; init; } = "";

    public string Name { get; init; } = "";
    public string Label { get; init; } = "";
    public string Faction { get; init; } = "";
    /// <summary>A profession from blocks.json, professions; empty: none.</summary>
    public string Profession { get; init; } = "";
    /// <summary>What it does, the most important first: attached blocks and own behaviours.</summary>
    public List<CharacterBehavior> Behaviors { get; init; } = [];
    public NpcLook Look { get; init; } = new();
    /// <summary>Only an animal or a monster: an instance from the game, e.g. WOLF. A human takes the look from "look".</summary>
    public string Beast { get; init; } = "";
    /// <summary>False: it does not stand in the world until somebody summons it with /spawn.</summary>
    public bool Placed { get; init; } = true;
    public int Health { get; init; } = 100;
    public int Strength { get; init; } = 10;
    public int Skill { get; init; } = 10;
    public WeaponMode? Fight { get; init; }
    /// <summary>Missing: as the character from "look.like"; an empty text: nothing.</summary>
    public string? Melee { get; init; }
    public string? Armor { get; init; }
    public List<NpcTask> Day { get; init; } = [];
    /// <summary>Reach of a strike in cm; missing: depends on the weapon.</summary>
    public double? AttackRange { get; init; }
    /// <summary>How far it sees (cm); missing: like everybody.</summary>
    public double? SightRadius { get; init; }
    /// <summary>Needs of an animal: growth per game hour, e.g. "hunger".</summary>
    public Dictionary<string, double> Needs { get; init; } = [];
}

/// <summary>The look: "like" copies a character from the game and the other fields change it.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NpcLook
{
    public string Like { get; init; } = "";
    public string? Body { get; init; }
    public int? Skin { get; init; }
    public string? Head { get; init; }
    public int? Face { get; init; }
    /// <summary>Style of walking, e.g. HUMANS_RELAXED.MDS.</summary>
    public string? Walk { get; init; }
    public float? Fatness { get; init; }

    /// <param name="model">The look of the character from "like"; null: an ordinary human.</param>
    public PlayerVisual? Over(PlayerVisual? model)
    {
        bool isPlain = Body is null && Skin is null && Head is null && Face is null;
        if (Like.Length > 0 && isPlain)
        {
            return model;
        }

        PlayerVisual look = model ?? new PlayerVisual("HUM_BODY_NAKED0", 1, "HUM_HEAD_PONY", 0, 0, 0);
        return look with
        {
            BodyModel = Body ?? look.BodyModel,
            BodyTxt = Skin ?? look.BodyTxt,
            HeadModel = Head ?? look.HeadModel,
            HeadTxt = Face ?? look.HeadTxt,
        };
    }
}

/// <summary>An entry of the day. Game hours as HH:MM.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class NpcTask
{
    public string From { get; init; } = "00:00";
    public string To { get; init; } = "24:00";
    /// <summary>What it does there, step by step, over and over. Missing: stands.</summary>
    public List<DayStep> Do { get; init; } = [];
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public float Angle { get; init; }
}
