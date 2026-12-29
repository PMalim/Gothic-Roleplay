namespace GothicRoleplay.Life;

/// <summary>The round of a guard.</summary>
public sealed partial class PlayerLife
{
    private const string PatrolPrefix = Prefix + "patrol/";

    /// <summary>The round the player is on; empty: none.</summary>
    public string Patrol => memory.Entries
        .FirstOrDefault(entry => entry.Value > 0 && entry.Fact.StartsWith(PatrolPrefix, StringComparison.OrdinalIgnoreCase))?.Fact[PatrolPrefix.Length..] ?? "";

    /// <summary>The post to visit now, counted from zero.</summary>
    public int Post => Math.Max(0, memory.Recall(PatrolPrefix + Patrol) - 1);

    public void StartPatrol(string patrol, DateTimeOffset now)
    {
        memory.ForgetAll(PatrolPrefix);
        memory.Remember(PatrolPrefix + patrol, 1, now);
    }

    public void VisitPost(DateTimeOffset now) => memory.Remember(PatrolPrefix + Patrol, Post + 2, now);

    public void EndPatrol() => memory.ForgetAll(PatrolPrefix);
}
