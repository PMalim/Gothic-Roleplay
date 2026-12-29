namespace GothicRoleplay.Nav;

/// <summary>Preparing the grid: neighbours of cells, distance from walls and connected regions.</summary>
public sealed partial class NavMap
{
    private void Connect(int node, int column, int layer, int direction)
    {
        if (layer == 0) return;
        int other = first[column] + layer - 1;
        if (other >= first[column + 1]) throw new InvalidDataException("Grid: a passage to a cell that does not exist.");
        neighbors[node * 4 + direction] = other;
        neighbors[other * 4 + direction + 2] = node;
    }

    private byte[] FindClearance()
    {
        var clearance = new byte[Count];
        Array.Fill(clearance, MaxClearance);
        var queue = new Queue<int>();
        for (int node = 0; node < Count; node++)
        {
            // The edge of the scan is not an obstacle, only the end of what is known, but one must not go there either.
            bool open = true;
            for (int direction = 0; direction < 4 && open; direction++)
            {
                int next = Neighbor(node, direction);
                // A corner: there must be a way across it too, or the corner of a fence sticks out into the cell.
                open = next >= 0 && Neighbor(next, (direction + 1) % 4) >= 0;
            }
            if (open) continue;
            clearance[node] = 0;
            queue.Enqueue(node);
        }
        while (queue.TryDequeue(out int node))
        {
            if (clearance[node] + 1 >= MaxClearance) continue;
            for (int direction = 0; direction < 4; direction++)
            {
                int next = Neighbor(node, direction);
                if (next < 0 || clearance[next] <= clearance[node] + 1) continue;
                clearance[next] = (byte)(clearance[node] + 1);
                queue.Enqueue(next);
            }
        }
        return clearance;
    }

    private int[] FindRegions()
    {
        var region = new int[Count];
        Array.Fill(region, -1);
        var sizes = new List<int>();
        var stack = new Stack<int>();
        for (int start = 0; start < Count; start++)
        {
            if (region[start] >= 0 || Clearance[start] == 0) continue;
            int size = 0;
            region[start] = sizes.Count;
            stack.Push(start);
            while (stack.TryPop(out int node))
            {
                size++;
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(node, direction);
                    if (next < 0 || region[next] >= 0 || Clearance[next] == 0) continue;
                    region[next] = sizes.Count;
                    stack.Push(next);
                }
            }
            sizes.Add(size);
        }
        int[] order = [.. Enumerable.Range(0, sizes.Count).OrderByDescending(i => sizes[i])];
        var rank = new int[sizes.Count];
        for (int i = 0; i < order.Length; i++) rank[order[i]] = i;
        for (int node = 0; node < Count; node++) if (region[node] >= 0) region[node] = rank[region[node]];
        Regions = sizes.Count;
        return region;
    }
}
