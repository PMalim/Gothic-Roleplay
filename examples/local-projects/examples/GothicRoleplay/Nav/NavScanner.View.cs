namespace GothicRoleplay.Nav;

/// <summary>The grid preview of a player.</summary>
public sealed partial class NavScanner
{
    private const int ViewCells = 24, ViewRun = 4;
    private readonly HashSet<int> viewers = [];

    private string Toggle(Player player)
    {
        int id = player.Id.Value;
        if (viewers.Remove(id))
        {
            server.Network.Send(player, new NavViewMessage(false, 0, 0, 0, [], [], [], [], [], []));
            return Tr("Grid view is off.");
        }
        viewers.Add(id);
        server.Network.Send(player, View(Map, player.Position));
        return Tr("Grid view: green = free, yellow = close to an obstacle, red = right next to it, violet = cut off from the rest.");
    }

    /// <summary>Strips of cells within 6 m, up to 4 m up and down.</summary>
    internal static NavViewMessage View(NavMap? map, Position at)
    {
        if (map is null) return new NavViewMessage(true, 0, 0, 0, [], [], [], [], [], []);
        List<byte> column = [], row = [], length = [], kinds = [];
        List<short> from = [], to = [];
        (int ci, int cj) = map.CellOf(at.X, at.Z);
        int i0 = ci - ViewCells, j0 = cj - ViewCells;
        for (int j = 0; j <= ViewCells * 2; j++)
        {
            var drawn = new HashSet<int>();
            for (int i = 0; i <= ViewCells * 2; i++)
            {
                (int node, int end) = map.Column(i0 + i, j0 + j);
                for (; node < end; node++)
                {
                    if (Math.Abs(map.HeightOf(node) - at.Y) > 400 || drawn.Contains(node)) continue;
                    int kind = Kind(map, node), last = node, run = 1;
                    while (run < ViewRun && i + run <= ViewCells * 2 && map.Neighbor(last, 0) is >= 0 and var next && Kind(map, next) == kind) { last = next; drawn.Add(next); run++; }
                    column.Add((byte)i); row.Add((byte)j); length.Add((byte)run); kinds.Add((byte)kind);
                    from.Add(map.HeightOf(node)); to.Add(map.HeightOf(last));
                }
            }
        }
        return new NavViewMessage(true, map.X + i0 * map.Cell, map.Z + (j0 + 0.5f) * map.Cell, map.Cell, [.. column], [.. row], [.. length], [.. from], [.. to], [.. kinds]);
    }

    private static int Kind(NavMap map, int node) => map.Region[node] switch { < 0 => 0, 0 => map.Clearance[node] >= 2 ? 2 : 1, _ => 3 };
}
