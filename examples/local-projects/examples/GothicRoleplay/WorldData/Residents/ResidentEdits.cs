using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Npcs;
using GothicRoleplay.Rules;
using GothicRoleplay.Storage;

namespace GothicRoleplay.WorldData;

/// <summary>Changes of one resident from khorinis.json. A missing field: stays as in the game.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ResidentEdit
{
    public string? Name { get; init; }
    public string? Label { get; init; }
    public string? Faction { get; init; }
    public string? Profession { get; init; }
    public List<CharacterBehavior>? Behaviors { get; init; }
    public int? Health { get; init; }
    public int? Strength { get; init; }
    public int? Skill { get; init; }
    public WeaponMode? Fight { get; init; }
    /// <summary>An empty text: nothing.</summary>
    public string? Melee { get; init; }
    public string? Armor { get; init; }
    public List<NpcTask>? Day { get; init; }

    public Resident Over(Resident resident) => resident with
    {
        Name = Name ?? resident.Name,
        Label = Label ?? resident.Label,
        Faction = Faction ?? resident.Faction,
        Profession = Profession ?? resident.Profession,
        Behaviors = Behaviors ?? resident.Behaviors,
        Health = Health ?? resident.Health,
        Strength = Strength ?? resident.Strength,
        Skill = Skill ?? resident.Skill,
        Fight = Fight ?? resident.Fight,
        Melee = Melee is null ? resident.Melee : NpcFactory.NullIfEmpty(Melee),
        Armor = Armor is null ? resident.Armor : NpcFactory.NullIfEmpty(Armor),
        Day = Day is null ? resident.Day : [.. Day.Select(NpcFactory.TaskOf)],
    };
}

/// <summary>
/// behaviors/resident-edits.json: changes of residents made in the panel. A separate file, because every /khorinis map makes
/// khorinis.json anew.
/// </summary>
public static class ResidentEdits
{
    public const string FileName = "resident-edits.json";

    public static IReadOnlyDictionary<string, ResidentEdit> Load(ContentSet content)
    {
        if (content.Find(FileName) is not { } text)
        {
            return new Dictionary<string, ResidentEdit>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, ResidentEdit>>(text, Json.Options) ?? [];
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"behaviors/{FileName}: {error.Message}", error);
        }
    }

    /// <summary>A change does not matter for a character that is gone after a new mapping.</summary>
    public static void Apply(IReadOnlyDictionary<string, ResidentEdit> edits, KhorinisMap map)
    {
        for (int i = 0; i < map.Residents.Count; i++)
        {
            if (edits.TryGetValue(map.Residents[i].Key, out ResidentEdit? edit))
            {
                map.Residents[i] = edit.Over(map.Residents[i]);
            }
        }
    }

    public static void Check(IReadOnlyDictionary<string, ResidentEdit> edits, RuleCatalog catalog, IReadOnlyCollection<string> professions, IReadOnlyCollection<string> factions)
    {
        foreach ((string key, ResidentEdit edit) in edits)
        {
            try
            {
                Demand(edit.Name is not "", Tr("'name' cannot be empty"));
                Demand(edit.Health is null or > 0, Tr("'health' must be greater than zero"));
                Demand(edit.Day is null or { Count: > 0 }, Tr("'day' must have at least one entry"));
                RuleCatalog.Demand(new[] { edit.Profession }.OfType<string>().Where(id => id.Length > 0), professions, Tr("profession"));
                RuleCatalog.Demand(new[] { edit.Faction }.OfType<string>(), factions, Tr("faction"));
                RuleCatalog.Demand(new[] { edit.Melee, edit.Armor }.OfType<string>().Where(item => item.Length > 0), catalog.Items, Tr("item"));
                foreach (NpcTask task in edit.Day ?? [])
                {
                    DayCheck.Demand($"{task.From}-{task.To}", task.Do, catalog.Items);
                }
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(Tr($"{FileName}, '{key}': {error.Message}"), error);
            }
        }
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
