namespace GothicRoleplay.Items;

/// <summary>An item being used: the timeline of its animation. Effects work only after the last step.</summary>
public sealed class ItemUse
{
    private readonly List<(TimeSpan At, string Ani)> steps = [];
    private readonly ItemAnimation animation;
    private TimeSpan endAt;
    private int next;

    public ItemUse(string item, ItemDefinition definition, ItemAnimation animation, TimeSpan now)
    {
        Item = item;
        Definition = definition;
        this.animation = animation;

        TimeSpan at = now;
        foreach (AnimationStep step in animation.Start)
        {
            steps.Add((at, step.Ani));
            at += TimeSpan.FromMilliseconds(step.Ms);
        }

        WorkFrom = at;
        steps.Add((at, animation.Loop.Ani));
        at += definition.Seconds is { } seconds ? TimeSpan.FromSeconds(seconds) : TimeSpan.FromMilliseconds(animation.Loop.Ms);
        AddEnd(at);
    }

    public string Item { get; }
    public ItemDefinition Definition { get; }
    /// <summary>When taking out ends and the activity starts.</summary>
    public TimeSpan WorkFrom { get; }
    /// <summary>Work at a station; null: an ordinary use of an item.</summary>
    public CraftOrder? Order { get; init; }
    /// <summary>Work on the soil of a field; null: the tool is used for show.</summary>
    public FieldJob? Job { get; init; }
    /// <summary>Work at a place from life.json; its Field is the id of the place.</summary>
    public FieldJob? Site { get; init; }
    /// <summary>Work with a tool or at a station, not eating or drinking: it ends when the player moves.</summary>
    public bool IsLasting => Definition.Reusable || Order is not null;
    public ItemHand Hand => animation.Hand;
    public TimeSpan DoneAt { get; private set; }
    /// <summary>The player interrupted the activity: the character puts the item away and there are no effects.</summary>
    public bool IsAbandoned { get; private set; }
    public string CurrentAnimation { get; private set; } = "";

    public bool IsDone(TimeSpan now) => now >= DoneAt;

    /// <summary>Animations whose time has come since the last question.</summary>
    public IReadOnlyList<string> Advance(TimeSpan now)
    {
        var due = new List<string>();
        while (next < steps.Count && now >= steps[next].At)
        {
            if (steps[next].Ani.Length > 0)
            {
                CurrentAnimation = steps[next].Ani;
                due.Add(CurrentAnimation);
            }

            next++;
        }

        return due;
    }

    /// <summary>
    /// Ends the activity early. Returns false when the character is already putting the item away or still taking it out.
    /// </summary>
    public bool Abandon(TimeSpan now)
    {
        if (now < WorkFrom || now >= endAt)
        {
            return false;
        }

        IsAbandoned = true;
        Advance(now);
        steps.RemoveRange(next, steps.Count - next);
        AddEnd(now);
        return true;
    }

    private void AddEnd(TimeSpan at)
    {
        endAt = at;
        foreach (AnimationStep step in animation.End)
        {
            steps.Add((at, step.Ani));
            at += TimeSpan.FromMilliseconds(step.Ms);
        }

        DoneAt = at;
    }
}
