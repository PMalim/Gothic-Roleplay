using System.Globalization;

namespace GothicRoleplay.Nav;

/// <summary>
/// The waypoint net of the world (points and roads between them) for places without a scan. Kept in
/// <c>Nav/newworld.ways</c>, because the G2O server does not know it. The file: the number of points, then "x y z" of each
/// and "a b" of every road.
/// </summary>
public sealed class WayNet
{
    private const int MaxRemembered = 5000;
    private static readonly Lazy<WayNet> Shipped = new(LoadShipped);
    private readonly Position[] points;
    private readonly List<int>[] neighbors;
    private readonly Dictionary<(int From, int To), IReadOnlyList<Position>> known = [];

    public WayNet(IReadOnlyList<Position> points, IEnumerable<(int From, int To)> roads)
    {
        this.points = [.. points];
        neighbors = [.. points.Select(_ => new List<int>())];
        foreach ((int from, int to) in roads)
        {
            neighbors[from].Add(to);
            neighbors[to].Add(from);
        }
    }

    /// <summary>Khorinis, from the resources of the DLL.</summary>
    public static WayNet Khorinis => Shipped.Value;

    public int Count => points.Length;

    /// <summary>
    /// Points of the road between the waypoints nearest to both places; an empty list when nothing connects them.
    /// </summary>
    public IReadOnlyList<Position> Between(Position from, Position to)
    {
        int start = Nearest(from), end = Nearest(to);
        if (start < 0) return [];
        if (known.TryGetValue((start, end), out IReadOnlyList<Position>? road)) return road;
        if (known.Count >= MaxRemembered) known.Clear();
        return known[(start, end)] = Search(start, end);
    }

    // Without points no road leaves: one cannot get anywhere from there.
    private int Nearest(Position at)
    {
        int best = -1;
        float shortest = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            if (neighbors[i].Count == 0) continue;
            float distance = Length(points[i], at);
            if (distance < shortest) (best, shortest) = (i, distance);
        }

        return best;
    }

    private IReadOnlyList<Position> Search(int start, int end)
    {
        var cost = new Dictionary<int, float> { [start] = 0 };
        var parent = new Dictionary<int, int>();
        var open = new PriorityQueue<int, float>();
        var closed = new HashSet<int>();
        open.Enqueue(start, 0);
        while (open.TryDequeue(out int node, out _))
        {
            if (node == end) return Trace(parent, start, end);
            if (!closed.Add(node)) continue;
            foreach (int next in neighbors[node])
            {
                float total = cost[node] + Length(points[node], points[next]);
                if (cost.TryGetValue(next, out float old) && old <= total) continue;
                (cost[next], parent[next]) = (total, node);
                open.Enqueue(next, total + Length(points[next], points[end]));
            }
        }

        return [];
    }

    private IReadOnlyList<Position> Trace(Dictionary<int, int> parent, int start, int end)
    {
        var road = new List<Position> { points[end] };
        for (int node = end; node != start;)
        {
            node = parent[node];
            road.Add(points[node]);
        }

        road.Reverse();
        return road;
    }

    private static float Length(Position a, Position b) => (float)a.DistanceTo(b).Centimeters;

    public static WayNet Read(TextReader reader)
    {
        float[] Numbers(string line) => [.. line.Split(' ').Select(part => float.Parse(part, CultureInfo.InvariantCulture))];
        int count = int.Parse(reader.ReadLine() ?? "0", CultureInfo.InvariantCulture);
        var points = new Position[count];
        for (int i = 0; i < count; i++)
        {
            float[] at = Numbers(reader.ReadLine() ?? throw new InvalidDataException("Waypoint net: the file is cut short."));
            points[i] = new Position(at[0], at[1], at[2]);
        }

        var roads = new List<(int, int)>();
        while (reader.ReadLine() is { Length: > 0 } line)
        {
            float[] ends = Numbers(line);
            roads.Add(((int)ends[0], (int)ends[1]));
        }

        return new WayNet(points, roads);
    }

    private static WayNet LoadShipped()
    {
        using Stream file = typeof(WayNet).Assembly.GetManifestResourceStream("newworld.ways")
            ?? throw new InvalidOperationException("There is no waypoint net in the DLL.");
        using var reader = new StreamReader(file);
        return Read(reader);
    }
}
