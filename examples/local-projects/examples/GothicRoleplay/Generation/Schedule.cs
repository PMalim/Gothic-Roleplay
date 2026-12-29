using System.Globalization;

namespace GothicRoleplay.Generation;

/// <summary>Hours of the day (like the TA_ routines in Gothic).</summary>
public static class Schedule
{
    public static int ParseMinutes(string text)
    {
        string[] parts = text.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int h)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int m) || h is < 0 or > 24 || m is < 0 or > 59)
            throw new FormatException(Tr($"The hour '{text}' must look like HH:MM."));
        return h * 60 + m;
    }

    public static bool InRange(int minute, int from, int to) => from <= to ? minute >= from && minute < to : minute >= from || minute < to;
}
