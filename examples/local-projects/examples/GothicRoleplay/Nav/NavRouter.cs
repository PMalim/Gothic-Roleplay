using System.Diagnostics;

namespace GothicRoleplay.Nav;

/// <summary>
/// Routes on a <see cref="NavMap"/>: A* in eight directions (dearer near obstacles), then straightening, so only bends are
/// left. Places where somebody got stuck are dear for a while, so the next route avoids them if it can.
/// </summary>
public sealed partial class NavRouter
{
    public const int MaxPoints = 48;
    private const float BlockedCost = 12;
    private static readonly TimeSpan BlockedFor = TimeSpan.FromSeconds(20);
    private static readonly float Diagonal = MathF.Sqrt(2);

    private readonly Dictionary<int, TimeSpan> blocked = [];
    private readonly PriorityQueue<int, float> open = new();
    private readonly Stopwatch watch = new();
    private NavMap? map;
    private float[] cost = [];
    private int[] parent = [], opened = [], closed = [];
    private int search;
    private TimeSpan step = TimeSpan.MinValue, now;

    public NavMap? Map
    {
        get => map;
        set
        {
            map = value;
            int count = value?.Count ?? 0;
            (cost, parent, opened, closed, search) = (new float[count], new int[count], new int[count], new int[count], 0);
            blocked.Clear();
        }
    }

    /// <summary>How much time one server step has to search for routes; who does not fit asks in the next one.</summary>
    public TimeSpan Allowance { get; set; } = TimeSpan.FromMilliseconds(4);
    public int Searches { get; private set; }

    /// <param name="last">The last place where the character surely stood on the grid (in a bed it is off the grid).</param>
    public NavAnswer Find(Position from, Position to, Position? last, TimeSpan time, out NavRoute? route)
    {
        route = null;
        now = time;
        if (map is null) return NavAnswer.None;
        (int start, int end) = Ends(from, to, last);
        if (start < 0 || end < 0) return NavAnswer.None;
        if (step != time) { step = time; watch.Reset(); }
        if (watch.Elapsed >= Allowance) return NavAnswer.Later;
        watch.Start();
        try
        {
            Searches++;
            if (!Search(start, end)) return NavAnswer.None;
            route = Straighten(start, end, from, to);
            return NavAnswer.Found;
        }
        finally { watch.Stop(); }
    }

    /// <summary>Whether the way straight ahead on the grid is free; null: the grid does not know.</summary>
    public bool? Clear(Position from, Position to)
    {
        if (map is null) return null;
        int start = map.Entry(from), end = map.Entry(to);
        return start < 0 || end < 0 ? null : !float.IsNaN(Line(start, end));
    }

    /// <summary>A random place within the radius one can reach without a long way round; null: not found.</summary>
    public Position? RandomNear(Position from, Position center, float radius, Random random)
    {
        if (map is null) return null;
        int start = map.Entry(from);
        if (start < 0) return null;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            double angle = random.NextDouble() * 2 * Math.PI, r = radius * Math.Sqrt(random.NextDouble());
            // The terrain may rise, so the floor is searched higher and lower than the middle too.
            var at = new Position(center.X + (float)(Math.Sin(angle) * r), center.Y, center.Z + (float)(Math.Cos(angle) * r));
            int node = map.Nearest(at, map.Cell, map.Region[start], 200);
            if (node >= 0 && map.Clearance[node] >= 2) { Position floor = map.Center(node); return new Position(floor.X, floor.Y + 90, floor.Z); }
        }
        return null;
    }

    /// <summary>Somebody got stuck here: cells around are dear for 20 s.</summary>
    public void Block(Position at, TimeSpan time)
    {
        if (map is null) return;
        now = time;
        foreach (int old in blocked.Where(p => p.Value <= time).Select(p => p.Key).ToArray()) blocked.Remove(old);
        (int ci, int cj) = map.CellOf(at.X, at.Z);
        for (int j = cj - 1; j <= cj + 1; j++)
            for (int i = ci - 1; i <= ci + 1; i++)
            {
                (int node, int end) = map.Column(i, j);
                for (; node < end; node++) if (map.HeightOf(node) < at.Y + 80 && map.HeightOf(node) > at.Y - 200) blocked[node] = time + BlockedFor;
            }
    }

    /// <summary>A point of the route right in front of the character (where the obstacle it got stuck on is).</summary>
    public static Position Ahead(NavRoute route, Position start, Position at, float distance)
    {
        Position best = at, previous = start;
        float nearest = float.MaxValue;
        foreach (NavPoint point in route.Points)
        {
            float dx = point.At.X - previous.X, dz = point.At.Z - previous.Z, length = MathF.Sqrt(dx * dx + dz * dz);
            if (length > 1)
            {
                float along = Math.Clamp(((at.X - previous.X) * dx + (at.Z - previous.Z) * dz) / length, 0, length);
                float ox = previous.X + dx * along / length - at.X, oz = previous.Z + dz * along / length - at.Z, off = ox * ox + oz * oz;
                if (off < nearest)
                {
                    nearest = off;
                    float reach = Math.Min(along + distance, length);
                    best = new Position(previous.X + dx * reach / length, at.Y, previous.Z + dz * reach / length);
                }
            }
            previous = point.At;
        }
        return best;
    }

    private (int Start, int End) Ends(Position from, Position to, Position? last)
    {
        int start = map!.Entry(from), end = map.Entry(to);
        if (end < 0) end = map.Nearest(to, 150, start >= 0 ? map.Region[start] : 0);
        if (end < 0) return (-1, -1);
        if (start >= 0 && map.Region[start] == map.Region[end]) return (start, end);
        if (last is { } known && Flat(known, from) < 300 && map.Entry(known) is >= 0 and var node && map.Region[node] == map.Region[end]) return (node, end);
        return (start >= 0 && map.HeightOf(start) < from.Y - 130 ? -1 : map.Nearest(from, 200, map.Region[end]), end);
    }

    private float Weight(int node)
    {
        float weight = map!.Clearance[node] switch { 0 => float.NaN, 1 => 2f, 2 => 1.3f, _ => 1f };
        return blocked.Count > 0 && blocked.TryGetValue(node, out TimeSpan until) && until > now ? weight + BlockedCost : weight;
    }

    private bool Search(int start, int end)
    {
        NavMap grid = map!;
        search++;
        open.Clear();
        (cost[start], parent[start], opened[start]) = (0, -1, search);
        open.Enqueue(start, 0);
        while (open.TryDequeue(out int node, out _))
        {
            if (closed[node] == search) continue;
            closed[node] = search;
            if (node == end) return true;
            for (int direction = 0; direction < 4; direction++)
            {
                int next = grid.Neighbor(node, direction);
                if (next >= 0 && grid.Clearance[next] > 0) Visit(node, next, end, 1);
                int corner = Corner(node, direction);
                if (corner >= 0) Visit(node, corner, end, Diagonal);
            }
        }
        return false;
    }

    private void Visit(int node, int next, int end, float length)
    {
        float total = cost[node] + length * Weight(next);
        if (opened[next] == search && total >= cost[next] - 0.0001f) return;
        (cost[next], parent[next], opened[next]) = (total, node, search);
        (int dx, int dz) = map!.Offset(next, end);
        dx = Math.Abs(dx); dz = Math.Abs(dz);
        open.Enqueue(next, total + Math.Max(dx, dz) + (Diagonal - 1) * Math.Min(dx, dz));
    }
}
