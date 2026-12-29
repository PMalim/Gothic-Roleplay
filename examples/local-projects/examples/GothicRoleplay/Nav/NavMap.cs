namespace GothicRoleplay.Nav;

/// <summary>
/// A walk grid from the ray scan (npc/navigation). A column may have several cells above each other (ground floor, first
/// floor, roof). A cell knows its neighbours in four directions (<see cref="Neighbor"/>), the distance from the nearest
/// obstacle (<see cref="Clearance"/>) and the connected region it belongs to (<see cref="Region"/>).
/// </summary>
public sealed partial class NavMap
{
    /// <summary>How many cells from an obstacle are counted; further away it is simply free.</summary>
    public const byte MaxClearance = 3;
    private const uint Magic = 0x3356414E; // "NAV3"

    private readonly int[] first;          // column -> number of its first cell (Width * Height + 1 values)
    private readonly short[] heights;
    private readonly byte[] links;         // lower 4 bits: the cell in the column to the east (+1), upper: to the north
    private readonly int[] neighbors;      // 4 per cell: east, north, west, south; -1 = no way
    private readonly int[] columns;

    public NavMap(float x, float z, int cell, int width, int height, byte[] counts, short[] heights, byte[] links)
    {
        if (cell <= 0 || width <= 0 || height <= 0 || counts.Length != width * height) throw new InvalidDataException("Grid: wrong size.");
        (X, Z, Cell, Width, Height, this.heights, this.links) = (x, z, cell, width, height, heights, links);
        first = new int[counts.Length + 1];
        for (int i = 0; i < counts.Length; i++) first[i + 1] = first[i] + counts[i];
        if (first[^1] != heights.Length || links.Length != heights.Length) throw new InvalidDataException("Grid: the number of cells does not match.");

        columns = new int[heights.Length];
        neighbors = new int[heights.Length * 4];
        Array.Fill(neighbors, -1);
        for (int column = 0; column < counts.Length; column++)
        {
            for (int node = first[column]; node < first[column + 1]; node++)
            {
                columns[node] = column;
                if (column % width + 1 < width) Connect(node, column + 1, links[node] & 15, 0);
                if (column + width < counts.Length) Connect(node, column + width, links[node] >> 4, 1);
            }
        }
        Clearance = FindClearance();
        Region = FindRegions();
    }

    public float X { get; }
    public float Z { get; }
    public int Cell { get; }
    public int Width { get; }
    public int Height { get; }
    public int Count => heights.Length;
    /// <summary>
    /// Cell → number of cells to the nearest edge or obstacle (0: right next to it), at most <see cref="MaxClearance"/>.
    /// </summary>
    public byte[] Clearance { get; }
    /// <summary>
    /// Cell → number of the region one can cross without rubbing against obstacles (0: the largest); -1: a cell at an
    /// obstacle.
    /// </summary>
    public int[] Region { get; }
    public int Regions { get; private set; }

    public int Neighbor(int node, int direction) => neighbors[node * 4 + direction];
    public short HeightOf(int node) => heights[node];
    public (int First, int End) Column(int i, int j) => i < 0 || j < 0 || i >= Width || j >= Height ? (0, 0) : (first[j * Width + i], first[j * Width + i + 1]);
    public (int I, int J) CellOf(float x, float z) => ((int)MathF.Floor((x - X) / Cell), (int)MathF.Floor((z - Z) / Cell));
    public Position Center(int node) => new(X + (columns[node] % Width + 0.5f) * Cell, heights[node], Z + (columns[node] / Width + 0.5f) * Cell);

    /// <summary>
    /// The nearest cell of a region one can enter, within <paramref name="radius"/> cm; -1: none. The position of a
    /// character is about a metre above the floor, so the floor may be lower, but not on another storey.
    /// </summary>
    public int Nearest(Position at, float radius, int region = -1, float above = 80)
    {
        (int ci, int cj) = CellOf(at.X, at.Z);
        int reach = (int)MathF.Ceiling(radius / Cell), best = -1;
        float bestDistance = radius * radius;
        for (int j = cj - reach; j <= cj + reach; j++)
        {
            for (int i = ci - reach; i <= ci + reach; i++)
            {
                (int from, int end) = Column(i, j);
                for (int node = from; node < end; node++)
                {
                    if (Region[node] < 0 || region >= 0 && Region[node] != region || heights[node] > at.Y + above || heights[node] < at.Y - 200) continue;
                    Position center = Center(node);
                    float dx = center.X - at.X, dz = center.Z - at.Z, distance = dx * dx + dz * dz;
                    if (distance <= bestDistance) (best, bestDistance) = (node, distance);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// The cell a character stands above (the highest floor under its middle), also right at a wall; −1: none.
    /// </summary>
    public int Under(Position at)
    {
        (int i, int j) = CellOf(at.X, at.Z);
        (int node, int end) = Column(i, j);
        for (; node < end; node++) if (heights[node] <= at.Y + 80) return heights[node] >= at.Y - 250 ? node : -1;
        return -1;
    }

    /// <summary>The nearest free cell one can reach from <paramref name="at"/> (so not behind a wall); −1: none.</summary>
    public int Entry(Position at)
    {
        int under = Under(at);
        if (under < 0 || Region[under] >= 0) return under;
        var seen = new HashSet<int> { under };
        var queue = new Queue<int>([under]);
        while (queue.TryDequeue(out int node) && seen.Count < 200)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                int next = Neighbor(node, direction);
                if (next < 0 || !seen.Add(next)) continue;
                if (Region[next] >= 0) return next;
                queue.Enqueue(next);
            }
        }
        return -1;
    }

    /// <summary>
    /// Goes straight from a point on the cell <paramref name="node"/> to another point; the cell at the end, or −1 when
    /// something stands in the way.
    /// </summary>
    public int Walk(int node, Position from, Position to)
    {
        float dx = to.X - from.X, dz = to.Z - from.Z;
        int samples = (int)(MathF.Sqrt(dx * dx + dz * dz) / 5) + 1;
        (int i, int j) = CellOf(from.X, from.Z);
        for (int s = 1; s <= samples && node >= 0; s++)
        {
            (int ni, int nj) = CellOf(from.X + dx * s / samples, from.Z + dz * s / samples);
            if (ni == i && nj == j) continue;
            int x = ni > i ? 0 : 2, z = nj > j ? 1 : 3;
            if (nj == j) node = Neighbor(node, x);
            else if (ni == i) node = Neighbor(node, z);
            else
            {
                int across = Neighbor(node, x), along = Neighbor(node, z);
                node = across >= 0 && Neighbor(across, z) >= 0 ? Neighbor(across, z) : along >= 0 ? Neighbor(along, x) : -1;
            }
            if (node >= 0 && Region[node] < 0) return -1;
            (i, j) = (ni, nj);
        }
        return node;
    }

    /// <summary>How many columns to the east and north the other cell is.</summary>
    public (int X, int Z) Offset(int from, int to) => (columns[to] % Width - columns[from] % Width, columns[to] / Width - columns[from] / Width);

    public void Save(string path)
    {
        string partial = path + ".tmp";
        using (var writer = new BinaryWriter(File.Create(partial)))
        {
            writer.Write(Magic); writer.Write(X); writer.Write(Z); writer.Write(Cell); writer.Write(Width); writer.Write(Height); writer.Write(Count);
            for (int i = 0; i + 1 < first.Length; i++) writer.Write((byte)(first[i + 1] - first[i]));
            foreach (short y in heights) writer.Write(y);
            writer.Write(links);
        }
        File.Move(partial, path, true);
    }

    public static NavMap Load(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        if (reader.ReadUInt32() != Magic) throw new InvalidDataException($"{path}: this is not a NAV3 grid.");
        float x = reader.ReadSingle(), z = reader.ReadSingle();
        int cell = reader.ReadInt32(), width = reader.ReadInt32(), height = reader.ReadInt32(), count = reader.ReadInt32();
        if (width <= 0 || height <= 0 || count < 0 || (long)width * height + count * 3L > reader.BaseStream.Length) throw new InvalidDataException($"{path}: the file is damaged.");
        byte[] counts = reader.ReadBytes(width * height);
        var heights = new short[count];
        for (int i = 0; i < count; i++) heights[i] = reader.ReadInt16();
        return new NavMap(x, z, cell, width, height, counts, heights, reader.ReadBytes(count));
    }
}
