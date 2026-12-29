namespace GothicRoleplay.WorldData;

/// <summary>
/// behaviors/groups.json: to which group a character from the game belongs. The first matching rule wins; an empty field of
/// a rule matches everybody.
/// </summary>
public sealed class GroupRules
{
    public const string FileName = "groups.json";

    /// <summary>Instances left out of the world, e.g. those whose waypoints the game never got.</summary>
    public List<string> Skip { get; init; } = [];
    public List<GroupRule> Groups { get; init; } = [];

    public bool Skips(string instance) => Skip.Contains(instance, StringComparer.OrdinalIgnoreCase);

    public GroupRule? Match(string instance, int guild, string waypoint) =>
        Groups.FirstOrDefault(rule => rule.Matches(instance, guild, waypoint));
}

public sealed class GroupRule
{
    public string Faction { get; init; } = "";
    public string Label { get; init; } = "";
    /// <summary>A profession from blocks.json, professions.</summary>
    public string Profession { get; init; } = "";
    /// <summary>Beginnings of instance names, e.g. "SLD_".</summary>
    public List<string> Instances { get; init; } = [];
    /// <summary>Guild numbers from the game.</summary>
    public List<int> Guilds { get; init; } = [];
    /// <summary>Beginnings of the names of waypoints where the character spends the day, e.g. "NW_FARM1".</summary>
    public List<string> Waypoints { get; init; } = [];

    public bool Matches(string instance, int guild, string waypoint) =>
        (Guilds.Count == 0 || Guilds.Contains(guild))
        && StartsWithAny(instance, Instances)
        && StartsWithAny(waypoint, Waypoints);

    private static bool StartsWithAny(string text, List<string> prefixes) =>
        prefixes.Count == 0 || prefixes.Any(prefix => text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
