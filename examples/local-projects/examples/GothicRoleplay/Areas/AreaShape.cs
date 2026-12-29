namespace GothicRoleplay.Areas;

/// <summary>Geometry of a closed outline of points [x, z] in centimetres.</summary>
public static class AreaShape
{
    public static bool Contains(IReadOnlyList<float[]> outline, float x, float z)
    {
        bool isInside = false;
        for (int i = 0, last = outline.Count - 1; i < outline.Count; last = i++)
        {
            float[] one = outline[i];
            float[] other = outline[last];
            if (one[1] > z != other[1] > z && x < (other[0] - one[0]) * (z - one[1]) / (other[1] - one[1]) + one[0])
            {
                isInside = !isInside;
            }
        }

        return isInside;
    }

    /// <summary>To the nearest edge, also from the inside.</summary>
    public static double DistanceToEdge(IReadOnlyList<float[]> outline, float x, float z)
    {
        double nearest = double.MaxValue;
        for (int i = 0, last = outline.Count - 1; i < outline.Count; last = i++)
        {
            nearest = Math.Min(nearest, DistanceToLine(outline[last], outline[i], x, z));
        }

        return nearest;
    }

    /// <summary>In square centimetres.</summary>
    public static double SizeOf(IReadOnlyList<float[]> outline)
    {
        double doubled = 0;
        for (int i = 0, last = outline.Count - 1; i < outline.Count; last = i++)
        {
            doubled += (double)outline[last][0] * outline[i][1] - (double)outline[i][0] * outline[last][1];
        }

        return Math.Abs(doubled) / 2;
    }

    private static double DistanceToLine(float[] from, float[] to, float x, float z)
    {
        double dx = to[0] - from[0];
        double dz = to[1] - from[1];
        double length = dx * dx + dz * dz;
        double part = length == 0 ? 0 : Math.Clamp(((x - from[0]) * dx + (z - from[1]) * dz) / length, 0, 1);
        return Math.Sqrt(Math.Pow(x - from[0] - part * dx, 2) + Math.Pow(z - from[1] - part * dz, 2));
    }
}
