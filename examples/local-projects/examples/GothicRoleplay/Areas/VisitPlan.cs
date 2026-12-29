namespace GothicRoleplay.Areas;

/// <summary>Draws once for every span of hours whether beasts come and when. Logic only, without the server.</summary>
public sealed class VisitPlan(Func<double> roll)
{
    /// <summary>Minutes of a day.</summary>
    public const int Day = 1440;

    /// <summary>Minutes since the start of the span at the last look; null: outside of it.</summary>
    private int? last;
    /// <summary>Minutes since the start of the span; null: not this time.</summary>
    private int? comesAt;

    /// <returns>True: it is time. It stays true until Done, e.g. when there is nobody to meet them yet.</returns>
    public bool IsTime(BeastVisit visit, int minute)
    {
        int length = (visit.To - visit.From + Day) % Day;
        length = length == 0 ? Day : length;
        int passed = (minute - visit.From + Day) % Day;
        if (passed >= length)
        {
            last = null;
            comesAt = null;
            return false;
        }

        if (last is null || passed < last)
        {
            comesAt = roll() < visit.Chance ? passed + (int)(roll() * (length - passed)) : null;
        }

        last = passed;
        return passed >= comesAt;
    }

    /// <summary>They have come; the next draw is in the next span.</summary>
    public void Done() => comesAt = null;
}
