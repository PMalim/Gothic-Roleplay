namespace GothicRoleplay.Storage;

/// <summary>What to change in the database after a new version of the behaviors/ files.</summary>
public sealed record SeedPlan(
    IReadOnlyList<ContentEntry> Written,
    IReadOnlyList<EntryKey> Removed,
    IReadOnlyDictionary<EntryKey, string> Seeds,
    IReadOnlyList<EntryKey> Kept)
{
    public bool IsEmpty => Written.Count == 0 && Removed.Count == 0;
}

/// <summary>
/// Joins the files with the database. A thing nobody touched in the panel takes the new version from the file. One changed
/// or removed in the panel stays as in the panel.
/// </summary>
public static class ContentSeed
{
    /// <param name="seeds">Hashes of what the files gave before.</param>
    public static SeedPlan Plan(IReadOnlyCollection<ContentEntry> files, IReadOnlyCollection<ContentEntry> database, IReadOnlyDictionary<EntryKey, string> seeds)
    {
        Dictionary<EntryKey, ContentEntry> stored = database.ToDictionary(entry => entry.Key);
        var written = new List<ContentEntry>();
        var removed = new List<EntryKey>();
        var kept = new List<EntryKey>();

        foreach (ContentEntry file in files)
        {
            ContentEntry? current = stored.GetValueOrDefault(file.Key);
            bool wasSeeded = seeds.TryGetValue(file.Key, out string? seed);
            if (wasSeeded && seed == file.Hash)
            {
                continue;
            }

            bool isUntouched = wasSeeded ? current?.Hash == seed : current is null;
            if (isUntouched)
            {
                written.Add(file);
            }
            else if (current?.Hash != file.Hash)
            {
                kept.Add(file.Key);
            }
        }

        HashSet<EntryKey> shipped = [.. files.Select(entry => entry.Key)];
        foreach ((EntryKey key, string seed) in seeds)
        {
            if (!shipped.Contains(key) && stored.TryGetValue(key, out ContentEntry? current) && current.Hash == seed)
            {
                removed.Add(key);
            }
        }

        return new SeedPlan(written, removed, files.ToDictionary(entry => entry.Key, entry => entry.Hash), kept);
    }

    public static IReadOnlyCollection<ContentEntry> Apply(SeedPlan plan, IReadOnlyCollection<ContentEntry> database)
    {
        HashSet<EntryKey> replaced = [.. plan.Removed, .. plan.Written.Select(entry => entry.Key)];
        return [.. database.Where(entry => !replaced.Contains(entry.Key)), .. plan.Written];
    }
}
