namespace GothicRoleplay.Agents;

/// <summary>
/// The place an NPC must not leave in a fight: where its routine wants it, or, when the fight met it far from there (on a
/// walk), where it was then. The post holds during the fight and on the way back, so fights cannot lead it further and
/// further away. Logic only, without the server.
/// </summary>
public sealed class FightPost
{
    /// <summary>After this long without a fight a new one starts from where the NPC is.</summary>
    private static readonly TimeSpan Settles = TimeSpan.FromSeconds(60);

    private Position? place;
    private TimeSpan? foughtAt;

    public void Clear()
    {
        place = null;
        foughtAt = null;
    }

    public Position Update(Position wanted, Position here, bool fights, TimeSpan now, double radius)
    {
        if (fights)
        {
            foughtAt = now;
        }

        if (place is { } held && (fights || now - foughtAt < Settles) && !IsBack(here, held, wanted, fights, radius))
        {
            return held;
        }

        Position post = wanted.DistanceTo(here).Centimeters <= radius ? wanted : here;
        place = post;
        return post;
    }

    private static bool IsBack(Position here, Position held, Position wanted, bool fights, double radius) =>
        !fights && held != wanted && wanted.DistanceTo(here).Centimeters <= radius;
}
