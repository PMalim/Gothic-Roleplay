using System.Globalization;
using System.Xml.Linq;
using GothicRoleplay.Characters;
using GothicRoleplay.Items;

namespace GothicRoleplay.WorldData;

/// <summary>Characters: who gets on the map, their numbers and their group.</summary>
public sealed partial class KhorinisMapper
{
    private static Dictionary<string, NpcStats> ReadStats(string dataFile)
    {
        var stats = new Dictionary<string, NpcStats>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(dataFile))
        {
            return stats;
        }

        foreach (XElement npc in XDocument.Load(dataFile).Descendants("npc"))
        {
            int Number(XElement? element, int fallback) =>
                int.TryParse(element?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;

            stats[npc.Element("instance")?.Value ?? ""] = new NpcStats(
                Number(npc.Element("max-health"), 100),
                Number(npc.Element("strength"), 10),
                Number(npc.Element("skill-weapon")?.Element("one-hand"), 10));
        }

        return stats;
    }

    private MappingResult Build()
    {
        var residents = new List<Resident>();
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (string startup in script.Functions.Where(IsWorldStartup))
        {
            foreach (ScriptCall call in script.CallsIn(startup).Where(call => call.Function == "WLD_INSERTNPC"))
            {
                if (call.Arguments is [int symbol, string point] && script.NameOf(symbol) is { } instance
                    && CreateResident(instance, point) is { } resident)
                {
                    residents.Add(resident with { Key = FreeKey(resident.Key, keys) });
                }
            }
        }

        return new MappingResult(
            new KhorinisMap { Residents = residents, Items = GothicItemList.Read(script, encoding) },
            new StationMap { Stations = world.Stations },
            new Life.ChestMap { Chests = world.Chests },
            world.Waypoints.Count,
            world.Freepoints.Count,
            skipped);
    }

    private static bool IsWorldStartup(string function) =>
        function.StartsWith(StartupPrefix, StringComparison.OrdinalIgnoreCase)
        && !function.Contains(DragonPart, StringComparison.OrdinalIgnoreCase);

    private static string FreeKey(string wanted, HashSet<string> keys)
    {
        string key = wanted;
        for (int number = 2; !keys.Add(key); number++)
        {
            key = $"{wanted}#{number}";
        }

        return key;
    }

    private Resident? CreateResident(string instance, string insertPoint)
    {
        IReadOnlyList<ScriptAssignment> body = script.AssignmentsIn(instance);
        object? Field(string name) => body.LastOrDefault(assignment => assignment.Field == name && assignment.Index == 0)?.Value;

        if (Field("C_NPC.GUILD") is not int guild || guild >= FirstMonsterGuild)
        {
            return null;
        }

        if (rules.Skips(instance))
        {
            skipped.Add($"{instance} (left out in {GroupRules.FileName})");
            return null;
        }

        string? routine = Field("C_NPC.DAILY_ROUTINE") is int symbol ? script.NameOf(symbol) : null;
        IReadOnlyList<ScriptCall> calls = routine is null ? [] : script.CallsIn(routine);
        string home = calls.Select(PointOf).Where(point => point.Length > 0).GroupBy(point => point)
            .MaxBy(group => group.Count())?.Key ?? insertPoint;

        if (rules.Match(instance, guild, home) is not { } rule)
        {
            skipped.Add($"{instance} (no rule in {GroupRules.FileName})");
            return null;
        }

        List<ResidentTask> day = CreateDay(calls, insertPoint);
        if (day.Count == 0)
        {
            skipped.Add($"{instance} (unknown place {insertPoint})");
            return null;
        }

        (string? melee, string? armor) = ReadGear(instance);
        NpcStats numbers = stats.GetValueOrDefault(instance) ?? new NpcStats(100, 10, 10);

        return new Resident
        {
            Key = instance.ToLowerInvariant(),
            Instance = instance.ToUpperInvariant(),
            Name = Decode(Field("C_NPC.NAME") as string ?? instance),
            Label = rule.Label,
            Faction = rule.Faction,
            Profession = rule.Profession,
            Health = Math.Max(1, numbers.Health),
            Strength = numbers.Strength,
            Skill = Math.Clamp(numbers.Skill, 0, 100),
            Fight = FightWith(melee),
            Melee = melee,
            Armor = armor,
            Overlay = ReadOverlay(instance),
            Fatness = ReadFatness(instance),
            Day = day,
        };
    }
}
