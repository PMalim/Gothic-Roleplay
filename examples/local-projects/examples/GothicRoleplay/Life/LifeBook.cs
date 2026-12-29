using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>behaviors/life.json: everyday life, so work, hunting, crime, rooms, horses and raids.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class LifeBook
{
    public const string FileName = "life.json";

    public LifeRules Rules { get; init; } = new();

    // Filled in place, because a dictionary made by the reader would be case-sensitive.
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, JobSite> Jobs { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Spot> Spots { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, RentRoom> Rooms { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, BeastPrey> Beasts { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, BeastPack> Packs { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Raid> Raids { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Gate> Gates { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Patrol> Patrols { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Wanted> Wanted { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Pocket> Pockets { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, House> Houses { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, TownEvent> Events { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, God> Gods { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>One character wins over everybody with the same body.</summary>
    public BeastPrey? PreyOf(string key, string body) => Beasts
        .Where(beast => NpcKey.Matches(key, beast.Key))
        .Select(beast => beast.Value)
        .FirstOrDefault() ?? Beasts.GetValueOrDefault(body);

    public Pocket? PocketOf(string npc) => Pockets.FirstOrDefault(pocket => NpcKey.Matches(npc, pocket.Key)).Value;

    public void Check(RuleCatalog catalog, BlockBook blocks)
    {
        Rules.Check(catalog);
        RuleCatalog.Demand([.. Rules.Hunger.Food.Keys, .. Rules.Ailments.Risky.Keys, .. Rules.Stable.Food], catalog.Items, Tr("item"));
        Each("jobs", Jobs, job => job.Check(catalog));
        Each("rooms", Rooms, room => room.Check(catalog));
        Each("spots", Spots, spot => spot.Check(this, catalog));
        Each("beasts", Beasts, beast => beast.Check(catalog));
        Each("packs", Packs, pack => pack.Check(catalog, blocks));
        Each("raids", Raids, raid => raid.Check(catalog));
        Each("gates", Gates, gate => gate.Check(catalog));
        Each("patrols", Patrols, patrol => patrol.Check(catalog));
        Each("wanted", Wanted, wanted => wanted.Check(this, catalog));
        Each("houses", Houses, house => house.Check());
        Each("events", Events, happening => happening.Check(catalog));
        Each("gods", Gods, god => god.Check(Rules.Faith, catalog));
        foreach ((string npc, Pocket pocket) in Pockets)
        {
            LifeCheck.Within($"pockets.{npc}", () => pocket.Check(npc, catalog));
        }
    }

    private static void Each<T>(string section, Dictionary<string, T> entries, Action<T> check)
    {
        foreach ((string id, T entry) in entries)
        {
            LifeCheck.Within($"{section}.{id}", () => check(entry));
        }
    }
}
