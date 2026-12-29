using System.IO.Compression;

namespace GothicRoleplay.WorldData.Relief;

/// <summary>A square grid over the world: its lower left corner and the side of a cell in centimetres.</summary>
public sealed record ReliefFrame(int Left, int Bottom, int CellSize, int Width, int Height)
{
    public int Column(float x) => (int)MathF.Floor((x - Left) / CellSize);

    public int Row(float z) => (int)MathF.Floor((z - Bottom) / CellSize);
}

/// <summary>Heights one can stand on, from the highest: a roof, a storey, the ground, a cave.</summary>
public sealed class HeightMap
{
    public const string FileName = "khorinis.heights";
    public const string PictureName = "khorinis.png";
    public const int MostLevels = 8;

    private readonly byte[] counts;
    private readonly int[] starts;
    private readonly short[] heights;

    /// <param name="counts">How many levels every cell has.</param>
    /// <param name="heights">Levels of all cells in order.</param>
    public HeightMap(ReliefFrame frame, byte[] counts, short[] heights)
    {
        Frame = frame;
        this.counts = counts;
        this.heights = heights;
        starts = new int[counts.Length];
        int next = 0;
        for (int cell = 0; cell < counts.Length; cell++)
        {
            starts[cell] = next;
            next += counts[cell];
        }
    }

    public ReliefFrame Frame { get; }

    public IReadOnlyList<short> LevelsAt(float x, float z)
    {
        int column = Frame.Column(x);
        int row = Frame.Row(z);
        if (column < 0 || row < 0 || column >= Frame.Width || row >= Frame.Height)
        {
            return [];
        }

        int cell = row * Frame.Width + column;
        return heights[starts[cell]..(starts[cell] + counts[cell])];
    }

    public static HeightMap Load(string path)
    {
        using var reader = new BinaryReader(new BrotliStream(File.OpenRead(path), CompressionMode.Decompress));
        var frame = new ReliefFrame(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        byte[] counts = reader.ReadBytes(frame.Width * frame.Height);
        var heights = new short[counts.Sum(count => count)];
        for (int i = 0; i < heights.Length; i++)
        {
            heights[i] = reader.ReadInt16();
        }

        return new HeightMap(frame, counts, heights);
    }

    public void Save(string path)
    {
        using var writer = new BinaryWriter(new BrotliStream(File.Create(path), CompressionLevel.Optimal));
        foreach (int value in new[] { Frame.Left, Frame.Bottom, Frame.CellSize, Frame.Width, Frame.Height })
        {
            writer.Write(value);
        }

        writer.Write(counts);
        foreach (short height in heights)
        {
            writer.Write(height);
        }
    }
}
