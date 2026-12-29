namespace GothicRoleplay.Agents;

/// <summary>
/// Learns how close one can get to a big body. Positions are centres, so a man pushing against a long beast never comes
/// within an arm's length of its centre. When he stops getting closer, that distance counts as touching. Logic only,
/// without the server.
/// </summary>
public sealed class BodyContact<TTarget> where TTarget : class
{
    /// <summary>Further than this (cm) it is an obstacle on the way and not the body.</summary>
    private const float Largest = 550;
    private const float Margin = 40;
    /// <summary>How much closer (cm) he has to get to be still coming.</summary>
    private const float Progress = 30;
    /// <summary>A target that moved this far (cm) is approached anew.</summary>
    private const float Moved = 80;
    private static readonly TimeSpan Pushes = TimeSpan.FromSeconds(1);
    /// <summary>The body is longer than wide, so what was learned at its side does not hold at its head.</summary>
    private static readonly TimeSpan Remembers = TimeSpan.FromSeconds(6);

    private TTarget? pushed, touched;
    private Position place;
    private float closest, reach;
    private TimeSpan since, seenAt, until;

    /// <summary>The next step of an approach. True: he touches the body.</summary>
    public bool Push(TTarget target, float distance, Position at, TimeSpan now)
    {
        bool isNew = pushed != target || now - seenAt > Pushes || at.DistanceTo(place).Centimeters > Moved;
        seenAt = now;
        if (isNew || distance > Largest || distance < closest - Progress)
        {
            pushed = target;
            place = at;
            closest = distance;
            since = now;
            return false;
        }

        if (now - since < Pushes)
        {
            return false;
        }

        pushed = null;
        touched = target;
        reach = distance + Margin;
        until = now + Remembers;
        return true;
    }

    /// <summary>The distance that is close enough for this target.</summary>
    public float Extend(TTarget? target, float distance, TimeSpan now) =>
        target is not null && target == touched && now < until ? Math.Max(distance, reach) : distance;
}
