namespace GothicRoleplay.Nav;

/// <summary>Straightens the found route.</summary>
public sealed partial class NavRouter
{
    /// <summary>
    /// The cell diagonally between the directions d and d + 1, when both sides are free and lead to the same cell; otherwise
    /// −1.
    /// </summary>
    private int Corner(int node, int direction)
    {
        int other = (direction + 1) % 4, a = map!.Neighbor(node, direction), b = map.Neighbor(node, other);
        if (a < 0 || b < 0 || map.Clearance[a] == 0 || map.Clearance[b] == 0) return -1;
        int corner = map.Neighbor(a, other);
        return corner >= 0 && corner == map.Neighbor(b, direction) && map.Clearance[corner] > 0 ? corner : -1;
    }

    /// <summary>Cost of going straight from cell to cell; NaN: something stands in the way.</summary>
    private float Line(int from, int to)
    {
        (int dx, int dz) = map!.Offset(from, to);
        int nx = Math.Abs(dx), nz = Math.Abs(dz), xDirection = dx > 0 ? 0 : 2, zDirection = dz > 0 ? 1 : 3, ix = 0, iz = 0, node = from, steps = 0;
        if (nx + nz == 0) return from == to ? 0 : float.NaN;
        float weights = 0;
        while (ix < nx || iz < nz)
        {
            long side = (1 + 2L * ix) * nz - (1 + 2L * iz) * nx;
            if (side == 0)
            {
                // Exactly through a corner: the first of the two directions is the one after which (d + 1) comes the other.
                node = Corner(node, (xDirection + 1) % 4 == zDirection ? xDirection : zDirection);
                ix++; iz++;
            }
            else if (side < 0) { node = map.Neighbor(node, xDirection); ix++; }
            else { node = map.Neighbor(node, zDirection); iz++; }
            if (node < 0 || map.Clearance[node] == 0) return float.NaN;
            weights += Weight(node);
            steps++;
        }
        return node == to ? MathF.Sqrt(nx * nx + nz * nz) * weights / steps : float.NaN;
    }

    private NavRoute Straighten(int start, int end, Position from, Position goal)
    {
        NavMap grid = map!;
        var path = new List<int>();
        for (int node = end; node >= 0; node = parent[node]) path.Add(node);
        path.Reverse();

        var points = new List<NavPoint>();
        float length = 0;
        bool truncated = false;
        for (int anchor = 0; anchor < path.Count - 1;)
        {
            int next = anchor + 1;
            // The furthest cell seen from a bend, as long as the straight line is not worse (e.g. closer to a wall) than the
            // road found.
            for (int j = anchor + 2, misses = 0; j < path.Count && misses < 12 && j - anchor <= 80; j++)
            {
                float line = Line(path[anchor], path[j]);
                if (line <= (cost[path[j]] - cost[path[anchor]]) * 1.02f + 0.01f) { next = j; misses = 0; }
                else misses++;
            }
            length += Flat(grid.Center(path[anchor]), grid.Center(path[next]));
            anchor = next;
            points.Add(new NavPoint(grid.Center(path[anchor]), grid.Clearance[path[anchor]]));
            if (points.Count == MaxPoints && anchor < path.Count - 1) { truncated = true; break; }
        }
        bool exact = !truncated && grid.Under(goal) == end;
        var last = new NavPoint(exact ? new Position(goal.X, grid.HeightOf(end), goal.Z) : grid.Center(end), grid.Clearance[end]);
        if (points.Count == 0) points.Add(last);
        else if (!truncated) points[^1] = last;
        // The road is counted between the middles of cells; a character and its goal stand beside them, and by a wall even
        // that matters.
        if (exact && points.Count > 1 && grid.Walk(grid.Under(points[^2].At), points[^2].At, last.At) != end) points.Insert(points.Count - 1, new NavPoint(grid.Center(end), grid.Clearance[end]));
        if (grid.Under(from) != start || grid.Walk(start, from, points[0].At) < 0) points.Insert(0, new NavPoint(grid.Center(start), grid.Clearance[start]));
        return new NavRoute(points, length, exact, truncated);
    }

    public static float Flat(Position a, Position b)
    {
        float dx = a.X - b.X, dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
