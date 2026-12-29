namespace GothicRoleplay.Agents;

/// <summary>When a chaser gives up: chaseRadius, chaseSeconds and chaseRestSeconds in settings.json.</summary>
public sealed record PursuitRules(double Radius, TimeSpan Patience, TimeSpan Rest);

/// <summary>
/// The chase of one character. It runs on while it gains on the target. When the target does not get closer it gives up
/// after a dozen seconds, and for a while does not see the target, to return calmly. Every strike starts the chase anew.
/// Nobody goes further from the post than the radius, however well the chase goes. Logic only, without the server.
/// </summary>
public sealed class Pursuit<TTarget> where TTarget : class
{
    /// <summary>This close (cm) it is still a fight and not a chase.</summary>
    private const float Near = 600;
    /// <summary>Whoever comes this close (cm) to one that returns has it on their neck again.</summary>
    private const float TooNear = 300;
    /// <summary>How much closer (cm) it has to get to be gaining.</summary>
    private const float Progress = 100;
    private static readonly TimeSpan FirstSteps = TimeSpan.FromSeconds(5);
    /// <summary>This long after a blow it does not turn its back on whoever stands near.</summary>
    private static readonly TimeSpan StillStruck = TimeSpan.FromSeconds(10);

    private readonly Dictionary<TTarget, TimeSpan> resting = [];
    private TTarget? target;
    private TimeSpan since;
    private TimeSpan struckAt = TimeSpan.MinValue;
    private bool isStruck;
    private float closest;

    public void Clear()
    {
        resting.Clear();
        target = null;
        isStruck = false;
        struckAt = TimeSpan.MinValue;
    }

    /// <summary>Somebody hit somebody: the fight goes on.</summary>
    public void Hit(TTarget other)
    {
        resting.Remove(other);
        isStruck = true;
        if (target == other)
        {
            target = null;
        }
    }

    /// <summary>Called to help: goes back to somebody it has let go.</summary>
    public void Resume(TTarget other) => resting.Remove(other);

    /// <summary>Has let them go and is still on its way back.</summary>
    public bool IsLeaving(TTarget other, float distance, TimeSpan now, PursuitRules rules)
    {
        if (!resting.TryGetValue(other, out TimeSpan gaveUp))
        {
            return false;
        }

        TimeSpan rested = now - gaveUp;
        if (rested < rules.Rest && (distance > TooNear || rested < FirstSteps))
        {
            return true;
        }

        resting.Remove(other);
        return false;
    }

    /// <summary>The next step of a chase. True: it is giving up right now.</summary>
    public bool GivesUp(TTarget? chased, float distance, float fromPost, TimeSpan now, PursuitRules rules)
    {
        if (isStruck)
        {
            isStruck = false;
            struckAt = now;
        }

        if (chased is null)
        {
            target = null;
            return false;
        }

        bool isNew = target is null;
        if (target != chased)
        {
            // Another one crossed the way: the same chase goes on, or two runners could keep it up for ever.
            target = chased;
            closest = distance;
        }

        bool isTooFar = fromPost > rules.Radius && !DefendsItself(distance, now);
        if (!isTooFar && (isNew || distance < closest - Progress))
        {
            since = now;
            closest = distance;
            return false;
        }

        if (distance <= Near)
        {
            since = now;
        }

        if (!isTooFar && now - since < rules.Patience)
        {
            return false;
        }

        target = null;
        resting[chased] = now;
        return true;
    }

    /// <summary>Whoever is being struck answers the one next to it, wherever it stands, but does not follow.</summary>
    private bool DefendsItself(float distance, TimeSpan now) =>
        struckAt != TimeSpan.MinValue && now - struckAt < StillStruck && distance <= Near;
}
