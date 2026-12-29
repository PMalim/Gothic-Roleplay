using System.Globalization;

namespace GothicRoleplay.Items;

/// <summary>Numbers and times in descriptions of items.</summary>
internal static class ItemText
{
    public static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString(CultureInfo.InvariantCulture);

    public static string Time(double seconds)
    {
        int whole = (int)Math.Ceiling(seconds);
        if (whole < 60)
        {
            return $"{whole} s";
        }

        return whole % 60 == 0 ? $"{whole / 60} min" : $"{whole / 60} min {whole % 60} s";
    }
}
