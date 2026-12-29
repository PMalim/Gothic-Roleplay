namespace GothicRoleplay.Items;

/// <summary>Work on the soil of a field: a round after a round, as long as the player has the strength.</summary>
public sealed class FieldJob(string field)
{
    public string Field { get; } = field;
    /// <summary>When the present round ends; null: the first one has not started.</summary>
    public TimeSpan? RoundEndsAt { get; private set; }

    /// <returns>True: a round has just ended.</returns>
    public bool Advance(TimeSpan now, TimeSpan round)
    {
        bool isDone = RoundEndsAt is { } end && now >= end;
        if (isDone || RoundEndsAt is null)
        {
            RoundEndsAt = now + round;
        }

        return isDone;
    }
}
