using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;

namespace GothicRoleplay.WorldData;

/// <summary>A resident of the world: one character from the game, its group and its day.</summary>
public sealed record Resident
{
    /// <summary>A lasting key (the instance in lower case); the database remembers relations and death by it.</summary>
    public string Key { get; init; } = "";
    public string Instance { get; init; } = "";
    public string Name { get; init; } = "";
    public string Label { get; init; } = "";
    /// <summary>A faction from settings.json, which is a group that fights together.</summary>
    public string Faction { get; init; } = "";
    /// <summary>
    /// A profession from blocks.json, professions, e.g. "MIL". A dialogue can be for everybody of one profession.
    /// </summary>
    public string Profession { get; init; } = "";
    /// <summary>
    /// What it does, the most important first: attached blocks and its own behaviours. Missing in khorinis.json: the everyday
    /// set (<see cref="BlockBook.Everyday"/>).
    /// </summary>
    public List<CharacterBehavior> Behaviors { get; init; } = [];
    public int Health { get; init; } = 100;
    public int Strength { get; init; } = 10;
    public int Skill { get; init; } = 10;
    public WeaponMode Fight { get; init; } = WeaponMode.Fists;
    public string? Melee { get; init; }
    public string? Armor { get; init; }
    /// <summary>A character from behaviors/npcs/ and not from the game.</summary>
    [JsonIgnore]
    public bool IsCustom { get; init; }
    /// <summary>An animal or a monster: has a body from the game and not a human with clothes.</summary>
    [JsonIgnore]
    public bool IsBeast { get; init; }
    /// <summary>False: it does not stand in the world until somebody summons it with /spawn.</summary>
    [JsonIgnore]
    public bool IsPlaced { get; init; } = true;
    /// <summary>Reach of a strike in cm; null: depends on the weapon.</summary>
    [JsonIgnore]
    public double? AttackRange { get; init; }
    /// <summary>How far it sees (cm); null: like everybody.</summary>
    [JsonIgnore]
    public double? SightRadius { get; init; }
    /// <summary>A need → growth per game hour, e.g. "hunger". Used by the trees of animals.</summary>
    [JsonIgnore]
    public Dictionary<string, double> Needs { get; init; } = [];
    /// <summary>An own look; null: as the instance.</summary>
    [JsonIgnore]
    public Npcs.NpcLook? Look { get; init; }
    /// <summary>Style of walking (an MDS overlay); an empty text: ordinary.</summary>
    public string Overlay { get; init; } = "";
    public float Fatness { get; init; }
    public List<ResidentTask> Day { get; init; } = [];

    /// <summary>Whether the body has to be created again, because the look, name or gear changed.</summary>
    public bool HasOtherBody(Resident other) => 
        this with { Day = other.Day, Behaviors = other.Behaviors, Needs = other.Needs } != other;

    /// <summary>The same character with its day moved so that it starts at this place.</summary>
    public Resident MovedTo(Position place)
    {
        Position first = Day[0].Position;
        return this with
        {
            Day = [.. Day.Select(task => task.MovedBy(place.X - first.X, place.Y - first.Y, place.Z - first.Z))],
        };
    }

    /// <summary>The task at a minute of the day; when the day has a gap, the last one started before it.</summary>
    public ResidentTask TaskAt(int minute)
    {
        ResidentTask? current = Day.FirstOrDefault(task => Schedule.InRange(minute, task.From % 1440, task.To % 1440));
        return current ?? Day.MinBy(task => (minute - task.From % 1440 + 1440) % 1440)!;
    }
}

/// <summary>One entry of the day; hours in minutes since midnight.</summary>
public sealed record ResidentTask(int From, int To, List<DayStep> Do, string Point, float X, float Y, float Z, float Angle)
{
    private static readonly List<DayStep> Idle = [new DayStep { Pose = DayThings.Standing }];

    /// <summary>Steps to do: when the sheet has none, the character just stands.</summary>
    [JsonIgnore]
    public IReadOnlyList<DayStep> Steps => Do is { Count: > 0 } ? Do : Idle;

    /// <summary>The main thing it uses then, e.g. STOVE, ITMI_RAKE or S_SIT; an empty text: none.</summary>
    [JsonIgnore]
    public string Activity => Steps.Select(step => step.Mob).OfType<string>().FirstOrDefault() ?? Steps.Select(step => step.Thing).OfType<string>().FirstOrDefault() ?? "";

    [JsonIgnore]
    public bool IsSleep => Steps.Any(step => step.IsSleep);

    /// <summary>It trains, so a weapon in hand is no reason to sheathe it.</summary>
    [JsonIgnore]
    public bool IsTraining => Steps.Any(step => step.DrawWeapon is true);

    [JsonIgnore]
    public Position Position => new(X, Y, Z);

    /// <summary>A point in front of the character: it should look that way at work.</summary>
    [JsonIgnore]
    public Position Ahead => AheadOf(X, Y, Z, Angle);

    public static Position AheadOf(float x, float y, float z, float angle) => new(
        x + MathF.Sin(angle * MathF.PI / 180) * 200,
        y,
        z + MathF.Cos(angle * MathF.PI / 180) * 200);

    public ResidentTask MovedBy(float x, float y, float z) => this with
    {
        X = X + x,
        Y = Y + y,
        Z = Z + z,
        Do = [.. (Do ?? []).Select(step => step.At is { } at ? step with { At = at with { X = at.X + x, Y = at.Y + y, Z = at.Z + z } } : step)],
    };
}
