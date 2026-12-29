using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>
/// Writes the waypoint net from the game files to <c>Nav/newworld.ways</c> (read by <see cref="Nav.WayNet"/>).
/// </summary>
internal static class WayNetFile
{
    public static int Write(string gothicDirectory, string target)
    {
        ZenWorld world = ZenWorld.Read(KhorinisMapper.ReadWorld(gothicDirectory));
        WorldPoint[] points = [.. world.Waypoints.Values.OrderBy(point => point.Name, StringComparer.Ordinal)];
        Dictionary<string, int> numbers = points.Select((point, i) => (point.Name, i)).ToDictionary(pair => pair.Name, pair => pair.i, StringComparer.OrdinalIgnoreCase);
        var text = new StringBuilder().Append(points.Length).Append('\n');
        foreach (WorldPoint point in points)
        {
            text.Append(FormattableString.Invariant($"{point.X:0} {point.Y:0} {point.Z:0}\n"));
        }

        foreach ((string from, string to) in world.Roads)
        {
            text.Append(numbers[from]).Append(' ').Append(numbers[to]).Append('\n');
        }

        File.WriteAllText(target, text.ToString());
        return points.Length;
    }
}
