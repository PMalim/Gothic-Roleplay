using GothicRoleplay.Persistence;

namespace GothicRoleplay.Storage;

/// <summary>
/// Content in PostgreSQL. The behaviors/ files only add to it (ContentSeed), and a copy on the disk saves a start without a
/// database.
/// </summary>
/// <param name="check">Throws when the content is wrong: a failed merge with the files must not break the database.</param>
public sealed class DatabaseStorage(ContentRepository repository, string files, string copy, Action<ContentSet> check, Action<string> log) : IContentStorage
{
    private bool isPrepared;

    public async Task<ContentSet> Load()
    {
        if (!isPrepared)
        {
            IReadOnlyList<string> applied = await repository.PrepareAsync().ConfigureAwait(false);
            if (applied.Count > 0)
            {
                log($"Database: migrations: {string.Join(", ", applied)}.");
            }

            isPrepared = true;
        }

        ContentSet content = ContentLayout.Join(await Merge(await repository.LoadAsync().ConfigureAwait(false)).ConfigureAwait(false));
        content.WriteTo(copy);
        return content;
    }

    /// <summary>The last known content, for when the database does not answer at the start.</summary>
    public ContentSet LoadCopy() => ContentSet.FromDirectory(Directory.Exists(copy) ? copy : files);

    public async Task<IReadOnlyList<string>> Save(string path, string? before, string? text)
    {
        IReadOnlyList<ContentEntry> old = before is null ? [] : ContentLayout.Split(path, before);
        IReadOnlyList<ContentEntry> wanted = text is null ? [] : ContentLayout.Split(path, text);
        // New order: write every row again, so the positions agree with each other.
        bool hasSameOrder = old.Select(entry => entry.Key).SequenceEqual(wanted.Select(entry => entry.Key));
        HashSet<ContentEntry> unchanged = hasSameOrder ? [.. old] : [];
        HashSet<EntryKey> kept = [.. wanted.Select(entry => entry.Key)];
        await repository.SaveAsync(
            wanted.Where(entry => !unchanged.Contains(entry)),
            old.Select(entry => entry.Key).Where(key => !kept.Contains(key))).ConfigureAwait(false);
        return [];
    }

    private async Task<IReadOnlyCollection<ContentEntry>> Merge(IReadOnlyList<ContentEntry> database)
    {
        ContentSet shipped = ContentSet.FromDirectory(files);
        if (shipped.Find("settings.json") is null)
        {
            // Half of a deployment: do not take it for removed content.
            return database;
        }

        IReadOnlyDictionary<EntryKey, string> seeds = await repository.LoadSeedsAsync().ConfigureAwait(false);
        SeedPlan plan;
        IReadOnlyCollection<ContentEntry> merged;
        try
        {
            plan = ContentSeed.Plan([.. ContentLayout.Split(shipped)], database, seeds);
            merged = ContentSeed.Apply(plan, database);
            IReadOnlyList<ContentEntry> upgraded = ContentUpgrade.Changed(merged);
            if (upgraded.Count > 0)
            {
                // Changed in the panel before the format changed: what was typed there has to survive.
                HashSet<EntryKey> replaced = [.. upgraded.Select(entry => entry.Key)];
                plan = plan with { Written = [.. plan.Written.Where(entry => !replaced.Contains(entry.Key)), .. upgraded] };
                merged = ContentSeed.Apply(plan, database);
            }

            if (!plan.IsEmpty)
            {
                check(ContentLayout.Join(merged));
            }
        }
        catch (Exception error) when (database.Count > 0 && error is InvalidDataException or TreeDefinitionException or System.Text.Json.JsonException or FormatException)
        {
            log($"Content: the new files of behaviors/ do not fit the database, so its content stays. {error.Message}");
            return database;
        }

        bool hasNewSeeds = plan.Seeds.Count != seeds.Count || plan.Seeds.Any(seed => seeds.GetValueOrDefault(seed.Key) != seed.Value);
        if (!plan.IsEmpty || hasNewSeeds)
        {
            await repository.SaveAsync(plan.Written, plan.Removed, plan.Seeds).ConfigureAwait(false);
            log($"Content: {plan.Written.Count} entries went from the files to the database, {plan.Removed.Count} were removed.");
            if (plan.Kept.Count > 0)
            {
                log($"Content: changed in the panel, so the new version from the files is not taken: {string.Join("; ", plan.Kept.Take(10))}{(plan.Kept.Count > 10 ? "…" : "")}");
            }
        }

        return merged;
    }
}
