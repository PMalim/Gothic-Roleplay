using GothicRoleplay.Nav;

namespace GothicRoleplay.Agents.Walking;

/// <summary>The road on which the server itself moves an NPC without a host: step by step, without a jump to the goal.</summary>
public sealed class WalkPath
{
    /// <summary>The middle of a character is this high above the floor (cm).</summary>
    public const float BodyHeight = 90;

    private readonly IReadOnlyList<Position> points;
    private int next;

    public WalkPath(Position from, IReadOnlyList<Position> points)
    {
        At = from;
        this.points = points;
    }

    public Position At { get; private set; }
    public bool IsDone => next >= points.Count;

    /// <summary>On the walk grid: the points lie on the floor.</summary>
    public static WalkPath OnGrid(Position from, NavRoute route) =>
        new(from, [.. route.Points.Select(point => new Position(point.At.X, point.At.Y + BodyHeight, point.At.Z))]);

    /// <summary>On the waypoints of the world; a point one would have to go back to is dropped.</summary>
    public static WalkPath AlongWaypoints(Position from, IReadOnlyList<Position> waypoints, Position to)
    {
        var road = new List<Position>(waypoints);
        if (road.Count > 1 && NavRouter.Flat(from, road[1]) < NavRouter.Flat(road[0], road[1])) road.RemoveAt(0);
        if (road.Count > 1 && NavRouter.Flat(to, road[^2]) < NavRouter.Flat(road[^1], road[^2])) road.RemoveAt(road.Count - 1);
        road.Add(to);
        return new WalkPath(from, road);
    }

    /// <summary>Walks this many centimetres and returns the new place.</summary>
    public Position Advance(float centimeters)
    {
        while (!IsDone)
        {
            Position target = points[next];
            float left = (float)At.DistanceTo(target).Centimeters;
            if (left > centimeters)
            {
                float part = centimeters / left;
                At = new Position(At.X + (target.X - At.X) * part, At.Y + (target.Y - At.Y) * part, At.Z + (target.Z - At.Z) * part);
                return At;
            }

            centimeters -= left;
            At = target;
            next++;
        }

        return At;
    }

    /// <summary>The first point of the road further than this (cm), where one surely can stand; null: none.</summary>
    public Position? FirstBeyond(float centimeters)
    {
        foreach (Position point in points)
        {
            if (NavRouter.Flat(At, point) > centimeters) return point;
        }

        return null;
    }
}
