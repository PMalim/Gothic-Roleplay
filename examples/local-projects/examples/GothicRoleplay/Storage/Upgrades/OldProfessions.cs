namespace GothicRoleplay.Storage;

/// <summary>Professions had invented names. Now they have the prefixes of instances from the game.</summary>
internal static class OldProfessions
{
    private const string ArchetypePrefix = "resident-";

    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["farmer"] = "BAU",
        ["citizen"] = "VLK",
        ["guard"] = "MIL",
        ["mercenary"] = "SLD",
        ["novice"] = "NOV",
        ["mage"] = "KDF",
        ["outlaw"] = "BDT",
        ["hunter"] = "OUT",
        ["raker"] = "BAU",
        ["sweeper"] = "BAU",
        ["cook"] = "BAU",
    };

    /// <summary>Paladins used to be guards, and water mages were mages.</summary>
    private static readonly Dictionary<string, string> Split = new(StringComparer.Ordinal) { ["MIL"] = "PAL", ["KDF"] = "KDW" };

    /// <summary>Everybody the old name meant.</summary>
    public static IEnumerable<string> Everybody(string name)
    {
        if (NewName(name) is not { } renamed)
        {
            yield break;
        }

        yield return renamed;
        if (Split.TryGetValue(renamed, out string? other))
        {
            yield return other;
        }
    }

    /// <returns>Null when it is not an old name of a profession or of an archetype.</returns>
    public static string? NewName(string name) =>
        Names.GetValueOrDefault(name.StartsWith(ArchetypePrefix, StringComparison.OrdinalIgnoreCase) ? name[ArchetypePrefix.Length..] : name);
}
