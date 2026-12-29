using GothicRoleplay.Nav;

namespace GothicRoleplay.Agents.Walking;

/// <summary>Remembers since when an NPC cannot leave one place.</summary>
public sealed class StuckWatch
{
    /// <summary>Whoever went further than this (cm) is not stuck, something only held them up.</summary>
    private const float SameSpot = 150;
    private const int EnoughFailures = 3;
    private Position spot;
    private TimeSpan since;

    public int Failures { get; private set; }

    public void Failed(Position at, TimeSpan now)
    {
        if (Failures == 0 || NavRouter.Flat(spot, at) > SameSpot)
        {
            (spot, since, Failures) = (at, now, 0);
        }

        Failures++;
    }

    public void Clear() => Failures = 0;

    public bool IsLongerThan(TimeSpan limit, TimeSpan now) => Failures >= EnoughFailures && now - since >= limit;
}
