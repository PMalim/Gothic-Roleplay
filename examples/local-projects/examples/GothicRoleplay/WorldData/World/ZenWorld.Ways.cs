using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>The waypoint net.</summary>
internal sealed partial class ZenWorld
{
    private void ReadWayNet()
    {
        at = Find(Encoding.Latin1.GetBytes("[WayNet"), 0);
        if (at < 0)
        {
            throw new InvalidDataException("The world has no waypoint net.");
        }

        at -= 3;
        var byNumber = new Dictionary<int, WorldPoint>();
        var ends = new List<int>();
        int depth = 0;

        do
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type != Text)
            {
                continue;
            }

            string text = AsText(value);
            if (text == "[]")
            {
                depth--;
                continue;
            }

            if (!text.StartsWith('['))
            {
                continue;
            }

            depth++;
            string[] parts = text.Trim('[', ']').Split(' ');
            if (parts.Length < 4 || !int.TryParse(parts[3], out int number))
            {
                continue;
            }

            if (parts[1] == "zCWaypoint" && ReadWaypoint() is { } point)
            {
                byNumber[number] = point;
                Waypoints[point.Name] = point;
                depth--;
            }

            if (parts[0].StartsWith("wayl", StringComparison.Ordinal) || parts[0].StartsWith("wayr", StringComparison.Ordinal))
            {
                ends.Add(number);
            }
        }
        while (depth > 0 && at < data.Length);

        for (int i = 0; i + 1 < ends.Count; i += 2)
        {
            if (byNumber.TryGetValue(ends[i], out WorldPoint? from) && byNumber.TryGetValue(ends[i + 1], out WorldPoint? to))
            {
                Roads.Add((from.Name, to.Name));
            }
        }
    }

    private WorldPoint? ReadWaypoint()
    {
        string? name = null;
        float[]? position = null;
        float[]? direction = null;
        while (at < data.Length)
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type == Text)
            {
                string text = AsText(value);
                if (text == "[]")
                {
                    break;
                }

                name ??= text.ToUpperInvariant();
            }
            else if (type is Vector or RawFloat && value.Length >= 12)
            {
                if (position is null)
                {
                    position = AsVector(value);
                }
                else
                {
                    direction ??= AsVector(value);
                }
            }
        }

        if (name is null || position is null)
        {
            return null;
        }

        float angle = direction is null ? 0 : AngleOf(direction[0], direction[2]);
        return new WorldPoint(name, position[0], position[1], position[2], angle);
    }
}
