namespace GothicRoleplay.WorldData.Relief;

/// <summary>Draws the world from above and writes the heights of all levels one can stand on.</summary>
internal sealed class ReliefMaker
{
    private const float Brightness = 1.25f;
    private const int Margin = 1000;
    /// <summary>How much room above a level is needed for somebody to stand on it.</summary>
    private const float Headroom = 170;
    private const float WalkableSlope = 0.55f;
    /// <summary>Colour of the emptiness beyond the edge of the world, the same as the background of the panel.</summary>
    private const uint Nothing = 0x0D0F11;

    private readonly ReliefFrame frame;
    private readonly float[] top;
    private readonly uint[] colors;
    private readonly float[] light;
    private readonly List<float>?[] floors;

    private ReliefMaker(ReliefFrame frame)
    {
        this.frame = frame;
        top = new float[frame.Width * frame.Height];
        Array.Fill(top, float.MinValue);
        colors = new uint[top.Length];
        Array.Fill(colors, Nothing);
        light = new float[top.Length];
        Array.Fill(light, 1 / Brightness);
        floors = new List<float>?[top.Length];
    }

    public static void Make(byte[] world, string directory, int cellSize)
    {
        MeshTriangle[] triangles = [.. WorldMesh.Read(world)];
        var maker = new ReliefMaker(FrameOf(triangles, cellSize));
        foreach (MeshTriangle triangle in triangles)
        {
            maker.Draw(triangle);
        }

        Directory.CreateDirectory(directory);
        PngFile.Write(Path.Combine(directory, HeightMap.PictureName), maker.frame.Width, maker.frame.Height, maker.Picture());
        maker.Heights().Save(Path.Combine(directory, HeightMap.FileName));
    }

    private static ReliefFrame FrameOf(MeshTriangle[] triangles, int cellSize)
    {
        Position[] land = [.. triangles.Where(triangle => !triangle.IsWater).Select(triangle => triangle.A)];
        int left = (int)land.Min(at => at.X) - Margin;
        int bottom = (int)land.Min(at => at.Z) - Margin;
        int width = ((int)land.Max(at => at.X) + Margin - left) / cellSize;
        int height = ((int)land.Max(at => at.Z) + Margin - bottom) / cellSize;
        return new ReliefFrame(left, bottom, cellSize, width, height);
    }

    private void Draw(MeshTriangle triangle)
    {
        (Position a, Position b, Position c) = (triangle.A, triangle.B, triangle.C);
        double area = (b.X - (double)a.X) * (c.Z - (double)a.Z) - (c.X - (double)a.X) * (b.Z - (double)a.Z);
        if (Math.Abs(area) < 1)
        {
            return;
        }

        (float shade, float slope) = Shade(a, b, c);
        int fromX = Math.Max(0, frame.Column(Math.Min(a.X, Math.Min(b.X, c.X))));
        int toX = Math.Min(frame.Width - 1, frame.Column(Math.Max(a.X, Math.Max(b.X, c.X))));
        int fromZ = Math.Max(0, frame.Row(Math.Min(a.Z, Math.Min(b.Z, c.Z))));
        int toZ = Math.Min(frame.Height - 1, frame.Row(Math.Max(a.Z, Math.Max(b.Z, c.Z))));
        for (int row = fromZ; row <= toZ; row++)
        {
            for (int column = fromX; column <= toX; column++)
            {
                double x = frame.Left + (column + 0.5) * frame.CellSize;
                double z = frame.Bottom + (row + 0.5) * frame.CellSize;
                double second = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / area;
                double third = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / area;
                if (second < 0 || third < 0 || second + third > 1)
                {
                    continue;
                }

                float height = (float)(a.Y + second * (b.Y - a.Y) + third * (c.Y - a.Y));
                Cover(row * frame.Width + column, height, triangle, shade, slope);
            }
        }
    }

    private void Cover(int cell, float height, MeshTriangle triangle, float shade, float slope)
    {
        if (!triangle.IsWater && slope >= WalkableSlope)
        {
            (floors[cell] ??= []).Add(height);
        }

        if (height > top[cell])
        {
            top[cell] = height;
            colors[cell] = triangle.Color;
            light[cell] = triangle.IsWater ? 1 : shade;
        }
    }

    private static (float Light, float Slope) Shade(Position a, Position b, Position c)
    {
        double ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z;
        double vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
        double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
        double length = Math.Sqrt(nx * nx + ny * ny + nz * nz) * Math.Sign(ny == 0 ? 1 : ny);
        (nx, ny, nz) = (nx / length, ny / length, nz / length);
        // The sun stands in the north-west, as on printed maps.
        double sun = Math.Max(0, nx * -0.5 + ny * 0.7 + nz * 0.5);
        return ((float)(0.5 + sun * 0.75), (float)ny);
    }

    private byte[] Picture()
    {
        var pixels = new byte[top.Length * 3];
        for (int row = 0; row < frame.Height; row++)
        {
            for (int column = 0; column < frame.Width; column++)
            {
                int cell = row * frame.Width + column;
                // The first line of a picture is the north, so the highest Z.
                int pixel = ((frame.Height - 1 - row) * frame.Width + column) * 3;
                for (int part = 0; part < 3; part++)
                {
                    // Colours are stored as blue, green, red.
                    uint channel = (colors[cell] >> (16 - part * 8)) & 0xFF;
                    pixels[pixel + part] = (byte)Math.Clamp(channel * light[cell] * Brightness, 0, 255);
                }
            }
        }

        return pixels;
    }

    private HeightMap Heights()
    {
        short[][] levels = [.. floors.Select(LevelsOf)];
        return new HeightMap(frame, [.. levels.Select(level => (byte)level.Length)], [.. levels.SelectMany(level => level)]);
    }

    private static short[] LevelsOf(List<float>? heights)
    {
        if (heights is null)
        {
            return [];
        }

        var levels = new List<short>();
        float above = float.MaxValue;
        foreach (float height in heights.OrderDescending())
        {
            if (above - height >= Headroom)
            {
                levels.Add((short)Math.Clamp(height, short.MinValue, short.MaxValue));
            }

            above = height;
        }

        return [.. levels.Take(HeightMap.MostLevels)];
    }
}
