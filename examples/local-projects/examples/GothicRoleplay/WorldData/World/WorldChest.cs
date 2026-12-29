namespace GothicRoleplay.WorldData;

/// <summary>A chest as the authors of the game placed it.</summary>
public sealed record WorldChest
{
    public string Model { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    /// <summary>Turns of the lock; 0: it is open.</summary>
    public int Pins { get; init; }
    public Dictionary<string, int> Items { get; init; } = [];
}
