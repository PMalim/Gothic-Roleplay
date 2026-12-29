namespace GothicRoleplay.Missions;

public sealed class MissionReward
{
    public int Gold { get; init; }
    public int Experience { get; init; }
    public Dictionary<string, int> Items { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Affinity of the character that receives the finished mission.</summary>
    public int Affinity { get; init; }
    /// <summary>Reputation in its community; a part goes to allies.</summary>
    public int Reputation { get; init; }
}
