namespace GothicRoleplay.Agents;

/// <summary>
/// Who stands nearby: the world split into squares, so senses do not look at every character. Logic only, without the
/// server.
/// </summary>
public sealed class Neighbours<T>
{
    private const float CellSize = 2000;
    private readonly Dictionary<(int X, int Z), List<T>> cells = [];

    public void Clear()
    {
        foreach (List<T> cell in cells.Values)
        {
            cell.Clear();
        }
    }

    public void Add(T item, Position at)
    {
        (int X, int Z) key = (CellOf(at.X), CellOf(at.Z));
        if (!cells.TryGetValue(key, out List<T>? cell))
        {
            cells[key] = cell = [];
        }

        cell.Add(item);
    }

    /// <summary>
    /// Everybody who may be closer than <paramref name="radius"/>. Slightly further ones too, so the caller checks the
    /// distance.
    /// </summary>
    public void Collect(Position around, float radius, List<T> found)
    {
        found.Clear();
        for (int x = CellOf(around.X - radius); x <= CellOf(around.X + radius); x++)
        {
            for (int z = CellOf(around.Z - radius); z <= CellOf(around.Z + radius); z++)
            {
                if (cells.TryGetValue((x, z), out List<T>? cell))
                {
                    found.AddRange(cell);
                }
            }
        }
    }

    private static int CellOf(float coordinate) => (int)MathF.Floor(coordinate / CellSize);
}
