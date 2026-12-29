namespace GothicRoleplay;

/// <summary>Numbers and conditions of riding, without the server, so they can be checked offline.</summary>
internal static class RideRules
{
    /// <summary>How much higher the rider sits than stands.</summary>
    public const float Height = 35.37f;
    public const byte Jump = 10;
    public const byte RightSide = 0;
    public const byte LeftSide = 1;

    /// <summary>Whoever stands still this long can be put back on the exact place.</summary>
    public static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(600);

    /// <summary>The side of the strike; a target almost straight ahead and a slight turn do not change it.</summary>
    public static byte SideOf(Position rider, Position facing, Position? enemy, double turned, byte current)
    {
        double left = enemy is { } at ? (at.Z - rider.Z) * facing.X - (at.X - rider.X) * facing.Z : -turned * 10;
        return left switch
        {
            > 20 => LeftSide,
            < -20 => RightSide,
            _ => current,
        };
    }

    /// <summary>Whether to correct the place of the horse: in motion only when it is really lost.</summary>
    public static bool NeedsCorrection(double apart, TimeSpan rested) => apart > 250 || (apart > 22 && rested >= Rest);

    public static bool Horse(string name) => name is "LAB_HORSE" or "LAB_HORSE_GREY" or "LAB_HORSE_CHESTNUT" or "LAB_HORSE_WHITE";

    public static bool Available(bool occupied, bool riding) => !occupied && !riding;

    public static bool Near(Position rider, Position horse) =>
        rider.DistanceTo(horse).Centimeters <= 265 && Math.Abs(horse.Y - rider.Y - Height) < 95;

    /// <summary>The place to the left of the horse, where the rider gets off.</summary>
    public static Position Beside(Position place, Position facing) => new(place.X - 83 * facing.Z, place.Y, place.Z + 83 * facing.X);

    /// <summary>The player may ask for gaits 1-7 and a jump, and only from a gait that is not a jump.</summary>
    public static bool CanChange(byte wanted, byte current, TimeSpan now, TimeSpan unlock) =>
        wanted is (>= 1 and <= 7) or Jump && current is >= 1 and <= 4 && wanted != current && now >= unlock;

    public static TimeSpan Duration(byte motion) => TimeSpan.FromMilliseconds(motion switch
    {
        5 or 6 or 7 => 1200,
        Jump => 1240,
        8 or 9 => 1080,
        _ => 0,
    });
}
