namespace GothicRoleplay.Items;

/// <summary>One step: an animation from HumanS.mds (empty: nothing new plays) and the time to the next step.</summary>
public sealed record AnimationStep
{
    public string Ani { get; init; } = "";
    public int Ms { get; init; }
}

public enum ItemHand : byte
{
    None = 0,
    Left = 1,
    Right = 2,
}

/// <summary>How an item is used: taking out, the activity (of any length) and putting away.</summary>
public sealed record ItemAnimation
{
    /// <summary>In which hand the item is seen.</summary>
    public ItemHand Hand { get; init; } = ItemHand.Right;
    public List<AnimationStep> Start { get; init; } = [];
    /// <summary>The activity. The field "seconds" of the item may replace its time.</summary>
    public AnimationStep Loop { get; init; } = new();
    public List<AnimationStep> End { get; init; } = [];

    /// <summary>The same time of work for a character the game already moves: nothing to play and nothing in the hand.</summary>
    public ItemAnimation Posed() => new() { Hand = ItemHand.None, Loop = Loop with { Ani = "" } };

    internal void Check(string where)
    {
        foreach (AnimationStep step in Start.Append(Loop).Concat(End))
        {
            if (step.Ms is < 0 or > 600_000)
            {
                throw new InvalidDataException(Tr($"{where}: the time of the step '{step.Ani}' must be from 0 to 600000 ms."));
            }
        }
    }
}
