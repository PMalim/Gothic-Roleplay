namespace GothicRoleplay.Relations;

/// <summary>What one NPC has been through with the player.</summary>
public sealed record NpcBond
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Label { get; init; }
    public required string Community { get; init; }
    /// <summary>From -100 (hates) to 100 (devoted friend).</summary>
    public int Affinity { get; init; }
    public int Talks { get; init; }
    public int Hits { get; init; }
    public int Kills { get; init; }
    public DateTimeOffset? LastTalkAt { get; init; }
}
