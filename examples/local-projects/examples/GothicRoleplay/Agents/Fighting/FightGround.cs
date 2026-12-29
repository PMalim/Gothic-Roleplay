namespace GothicRoleplay.Agents;

/// <summary>
/// Where a group fights a player, and who was called there. The nearest members come running even when it is far from
/// their own places, which otherwise hold them. Logic only, without the server.
/// </summary>
public sealed class FightGround<TMember> where TMember : notnull
{
    /// <summary>How far (cm) from the last blow the called ones still follow the player.</summary>
    public const float Radius = 1500;
    /// <summary>After this long without a blow nobody is called any more.</summary>
    private static readonly TimeSpan Lasts = TimeSpan.FromSeconds(60);

    private sealed class Fight
    {
        public Position Place;
        public TimeSpan StruckAt;
        public HashSet<TMember> Called = [];
    }

    private readonly Dictionary<(string Group, string Player), Fight> fights = [];

    /// <summary>The player struck somebody here. Returns the members who have just been called.</summary>
    /// <param name="members">Living members with their distance (cm) from this place.</param>
    public IReadOnlyList<TMember> Struck(
        string group, string player, Position place, TimeSpan now, IEnumerable<(TMember Member, float Distance)> members, float radius, int helpers)
    {
        if (!fights.TryGetValue(Key(group, player), out Fight? fight))
        {
            fights[Key(group, player)] = fight = new Fight();
        }

        // The one who was struck is the nearest, and does not count as a helper.
        HashSet<TMember> nearest = [.. members
            .Where(member => member.Distance <= radius)
            .OrderBy(member => member.Distance)
            .Take(helpers + 1)
            .Select(member => member.Member)];
        bool isOver = now - fight.StruckAt > Lasts;
        TMember[] fresh = [.. nearest.Where(member => isOver || !fight.Called.Contains(member))];
        fight.Place = place;
        fight.StruckAt = now;
        fight.Called = nearest;
        return fresh;
    }

    /// <summary>The place of the fight for a member who was called; null: the fight does not call this one.</summary>
    public Position? For(TMember member, string group, string player, TimeSpan now) =>
        fights.TryGetValue(Key(group, player), out Fight? fight) && now - fight.StruckAt <= Lasts && fight.Called.Contains(member)
            ? fight.Place
            : null;

    public void Forget(string player)
    {
        foreach ((string Group, string Player) key in fights.Keys.Where(key => key.Player == player.ToLowerInvariant()).ToArray())
        {
            fights.Remove(key);
        }
    }

    private static (string, string) Key(string group, string player) => (group.ToLowerInvariant(), player.ToLowerInvariant());
}
