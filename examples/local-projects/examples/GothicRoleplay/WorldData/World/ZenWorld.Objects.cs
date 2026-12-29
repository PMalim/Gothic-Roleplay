using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>Objects of the world: freepoints, items and stations.</summary>
internal sealed partial class ZenWorld
{
    private void ReadFreepoints()
    {
        byte[] opening = Encoding.Latin1.GetBytes("zCVobSpot:zCVob ");
        for (int found = Find(opening, 0); found >= 0; found = Find(opening, found + opening.Length))
        {
            at = found;
            while (data[at] != ']')
            {
                at++;
            }

            at++;
            if (ReadSpot() is { } spot)
            {
                Freepoints.Add(spot);
            }
        }
    }

    /// <summary>
    /// Where this item lies in the world of the game. Apart from the rest, because only authors of mission fields need it.
    /// </summary>
    public static IReadOnlyList<WorldPoint> ItemsIn(byte[] data, string instance)
    {
        var world = new ZenWorld(data);
        var items = new List<WorldPoint>();
        byte[] opening = Encoding.Latin1.GetBytes(" oCItem:zCVob ");
        for (int found = world.Find(opening, 0); found >= 0; found = world.Find(opening, found + opening.Length))
        {
            world.at = found;
            while (data[world.at] != ']')
            {
                world.at++;
            }

            world.at++;
            if (world.ReadItem(instance) is { } item)
            {
                items.Add(item);
            }
        }

        return items;
    }

    private WorldPoint? ReadItem(string instance)
    {
        float[]? position = null;
        while (at < data.Length)
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type == Raw && value.Length >= SpotRotationOffset)
            {
                position ??= AsVector(value[SpotPositionOffset..]);
                continue;
            }

            string text = type == Text ? AsText(value) : "";
            if (text == "[]")
            {
                return null;
            }

            if (position is not null && text.Equals(instance, StringComparison.OrdinalIgnoreCase))
            {
                return new WorldPoint(instance, position[0], position[1], position[2], 0);
            }
        }

        return null;
    }

    /// <summary>Objects to use and beds, without chests, doors and ladders.</summary>
    private void ReadStations()
    {
        ReadStations(" oCMobInter:oCMOB:zCVob ");
        ReadStations(" oCMobBed:oCMobInter:oCMOB:zCVob ");
        // The authors of Khorinis saved most beds as doors.
        ReadStations(" oCMobDoor:oCMobInter:oCMOB:zCVob ", "BEDHIGH");
    }

    /// <param name="only">Only objects of this kind; null: all.</param>
    private void ReadStations(string className, string? only = null)
    {
        byte[] opening = Encoding.Latin1.GetBytes(className);
        for (int found = Find(opening, 0); found >= 0; found = Find(opening, found + opening.Length))
        {
            at = found;
            while (data[at] != ']')
            {
                at++;
            }

            at++;
            if (ReadStation() is { } station && (only is null || station.Scheme == only))
            {
                Stations.Add(station);
            }
        }
    }

    private WorldStation? ReadStation()
    {
        float[]? position = null;
        while (at < data.Length)
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type == Raw && value.Length >= SpotRotationOffset)
            {
                position = AsVector(value[SpotPositionOffset..]);
                continue;
            }

            if (type != Text)
            {
                continue;
            }

            // After the position: an optional name of the object, then its model.
            string text = AsText(value).ToUpperInvariant();
            if (text.StartsWith('['))
            {
                return null;
            }

            if (position is not null && Path.GetExtension(text) is ".MDS" or ".ASC" or ".3DS" or ".MDL")
            {
                string scheme = Path.GetFileNameWithoutExtension(text).Split('_')[0];
                return new WorldStation(scheme, MathF.Round(position![0]), MathF.Round(position[1]), MathF.Round(position[2]), text);
            }
        }

        return null;
    }

    private WorldPoint? ReadSpot()
    {
        float[]? position = null;
        float angle = 0;
        while (at < data.Length)
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type == Text)
            {
                string text = AsText(value);
                if (text.StartsWith('['))
                {
                    return null;
                }

                return position is null || text.Length == 0 ? null : new WorldPoint(text.ToUpperInvariant(), position[0], position[1], position[2], angle);
            }

            if (type == Raw && value.Length >= SpotRotationOffset + 36)
            {
                position = AsVector(value[SpotPositionOffset..]);
                // Rows of the rotation matrix; the third column is the direction the spot faces.
                angle = AngleOf(AsReal(value[(SpotRotationOffset + 8)..]), AsReal(value[(SpotRotationOffset + 32)..]));
            }
        }

        return null;
    }
}
