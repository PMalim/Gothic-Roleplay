using GothicRoleplay.Rules;

namespace GothicRoleplay.Missions;

/// <summary>behaviors/missions.json: missions and fields with items to gather.</summary>
public sealed class MissionBook
{
    public const string FileName = "missions.json";

    private const string DonePrefix = "done:";

    public Dictionary<string, MissionDefinition> Missions { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ItemField> Fields { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public MissionDefinition? Find(string mission) => Missions.GetValueOrDefault(mission);

    /// <summary>For the first time, or again when the mission repeats.</summary>
    public bool CanTake(string id, MissionLog log, IStoryView? story)
    {
        if (Find(id) is not { } mission || log.IsActive(id))
        {
            return false;
        }

        if (!log.IsDone(id))
        {
            return true;
        }

        string fact = DoneFact(id);
        return mission.Repeat is { } repeat && story is not null && repeat.Allows(Math.Max(1, story.Recall(fact)), story.TimeSince(fact));
    }

    /// <summary>Under this name the player's memory keeps how many times they finished it and when last.</summary>
    public static string DoneFact(string mission) => $"{DonePrefix}{mission}";

    /// <summary>Missions finished at least once, by the player's memory.</summary>
    public static IEnumerable<string> DoneIn(IEnumerable<Players.MemoryEntry> memory) => memory
        .Where(entry => entry.Value > 0 && entry.Fact.StartsWith(DonePrefix, StringComparison.OrdinalIgnoreCase))
        .Select(entry => entry.Fact[DonePrefix.Length..]);
}
