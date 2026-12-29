using GothicRoleplay.Nav;

namespace GothicRoleplay.Agents.Walking;

/// <summary>Roads for NPCs no client moves: the walk grid, and beyond it the waypoints of the world.</summary>
public sealed class Roads(NavRouter nav, WayNet ways)
{
    /// <summary>How much further on its route an NPC that got stuck is placed (cm).</summary>
    private const float RescueStep = 250;

    /// <summary>Later: this server step had no time left to search. None: no road is known.</summary>
    public NavAnswer Find(NpcAgent agent, Position goal, TimeSpan now, out WalkPath? path)
    {
        path = null;
        NavAnswer answer = nav.Find(agent.Position, goal, agent.OnGrid, now, out NavRoute? route);
        if (answer == NavAnswer.Later) return answer;
        path = route is not null ? WalkPath.OnGrid(agent.Position, route) : ByWaypoints(agent.Position, goal);
        return path is null ? NavAnswer.None : NavAnswer.Found;
    }

    /// <summary>
    /// A free place a bit further on the road, for one that got stuck; null: it is not known where one may stand.
    /// </summary>
    public Position? FreeSpot(NpcAgent agent, Position goal, TimeSpan now)
    {
        if (nav.Find(agent.Position, goal, agent.OnGrid, now, out NavRoute? route) == NavAnswer.Later) return null;
        return route is not null
            ? WalkPath.OnGrid(agent.Position, route).Advance(RescueStep)
            : ByWaypoints(agent.Position, goal)?.FirstBeyond(RescueStep / 2);
    }

    private WalkPath? ByWaypoints(Position from, Position to)
    {
        IReadOnlyList<Position> road = ways.Between(from, to);
        return road.Count == 0 ? null : WalkPath.AlongWaypoints(from, road, to);
    }
}
