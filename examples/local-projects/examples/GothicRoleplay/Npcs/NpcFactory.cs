using GothicRoleplay.Characters.Day;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Npcs;

/// <summary>Turns the file of a character into a resident, the same as those from khorinis.json.</summary>
public static class NpcFactory
{
    private const string PlayerInstance = "PC_HERO";
    private const int LastMinute = 1440;

    public static Resident Create(string key, NpcDefinition npc, KhorinisMap khorinis)
    {
        Resident? model = khorinis.OfInstance(npc.Look.Like);
        string? melee = npc.Melee ?? model?.Melee;
        return new Resident
        {
            Key = key,
            IsCustom = true,
            Instance = InstanceOf(npc),
            Look = npc.Beast.Length > 0 ? null : npc.Look,
            Name = npc.Name,
            Label = npc.Label,
            Faction = npc.Faction,
            Profession = npc.Profession,
            Behaviors = npc.Behaviors,
            IsBeast = npc.Beast.Length > 0,
            IsPlaced = npc.Placed,
            AttackRange = npc.AttackRange,
            SightRadius = npc.SightRadius,
            Needs = npc.Needs,
            Health = npc.Health,
            Strength = npc.Strength,
            Skill = npc.Skill,
            Fight = npc.Fight ?? (string.IsNullOrEmpty(melee) ? WeaponMode.Fists : model?.Fight ?? WeaponMode.OneHandedSword),
            Melee = NullIfEmpty(melee),
            Armor = NullIfEmpty(npc.Armor ?? model?.Armor),
            Overlay = npc.Look.Walk ?? model?.Overlay ?? "",
            Fatness = npc.Look.Fatness ?? model?.Fatness ?? 0,
            Day = [.. npc.Day.Select(TaskOf)],
        };
    }

    private static string InstanceOf(NpcDefinition npc) =>
        (npc.Beast.Length > 0 ? npc.Beast : npc.Look.Like.Length > 0 ? npc.Look.Like : PlayerInstance).ToUpperInvariant();

    /// <param name="communityFactions">Factions that have their community.</param>
    public static void Check(NpcDefinition npc, RuleCatalog catalog, IReadOnlyCollection<string> professions, IReadOnlyCollection<string> factions, IReadOnlyCollection<string> communityFactions)
    {
        Demand(npc.Name.Length > 0, Tr("'name' is missing"));
        Demand(npc.Label.Length > 0, Tr("'label' (a job or a role, e.g. 'Smith') is missing"));
        Demand(npc.Day.Count > 0, Tr("'day' is missing: where and when the character is. The command /create writes the place you stand in"));
        Demand(npc.Health > 0, Tr("'health' must be greater than zero"));
        RuleCatalog.Demand(new[] { npc.Profession }.Where(id => id.Length > 0), professions, Tr("profession"));
        if (npc.Beast.Length > 0)
        {
            RuleCatalog.Demand([npc.Faction], factions, Tr("faction"));
        }
        else
        {
            RuleCatalog.Demand([npc.Faction], communityFactions, Tr("faction") + " (settings.json, communities)");
        }

        RuleCatalog.Demand(new[] { npc.Melee, npc.Armor }.OfType<string>().Where(item => item.Length > 0), catalog.Items, Tr("item"));
        foreach (NpcTask task in npc.Day)
        {
            DayCheck.Demand($"{task.From}-{task.To}", task.Do, catalog.Items);
        }
    }

    internal static ResidentTask TaskOf(NpcTask task) => new(
        Schedule.ParseMinutes(task.From) % LastMinute,
        Schedule.ParseMinutes(task.To),
        task.Do,
        "",
        task.X,
        task.Y,
        task.Z,
        task.Angle);

    internal static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text.ToUpperInvariant();

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
