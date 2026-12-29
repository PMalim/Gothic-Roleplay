using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>The walkable grid: floors, walls and saving.</summary>
internal static class NavMapChecks
{
    public static void Run(CheckThat Check)
    {
        // Nav map: a 9 x 5 floor split by a wall at column 4 with a gap in row 2..4, and an upper floor over the first columns.
        const int w = 12, h = 8;
        NavMap Build(int gap)
        {
            var counts = new byte[w * h]; var heights = new List<short>(); var links = new List<byte>();
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    bool upper = i < 4;
                    counts[j * w + i] = (byte)(upper ? 2 : 1);
                    int east = i == w - 1 || i == 5 && j >= gap ? 0 : 1, north = j == h - 1 ? 0 : 1;
                    if (upper) { heights.Add(300); links.Add((byte)((i == 3 ? 0 : 1) | north << 4)); }
                    heights.Add(0);
                    links.Add((byte)((east == 0 ? 0 : i < 3 ? 2 : 1) | (north == 0 ? 0 : upper ? 2 : 1) << 4));
                }
            return new NavMap(1000, 2000, 25, w, h, counts, [.. heights], [.. links]);
        }
        NavMap closed = Build(0), open = Build(6);
        int left = closed.Nearest(new Position(1050, 100, 2100), 100), right = closed.Nearest(new Position(1230, 100, 2100), 100), up = closed.Nearest(new Position(1050, 400, 2100), 100);
        Check("nav: nearest picks the right floor", closed.HeightOf(left) == 0 && closed.HeightOf(up) == 300);
        Check("nav: a wall splits regions", closed.Region[left] != closed.Region[right] && closed.Region[up] != closed.Region[left]);
        Check("nav: a gap joins regions", open.Region[open.Nearest(new Position(1050, 100, 2100), 100)] == open.Region[open.Nearest(new Position(1230, 100, 2100), 100)]);
        Check("nav: cells at a wall have no clearance", closed.Clearance[closed.Column(5, 4).First] == 0 && closed.Clearance[closed.Column(6, 4).First] == 0);
        bool symmetric = true;
        for (int node = 0; node < open.Count; node++)
            for (int d = 0; d < 4; d++) if (open.Neighbor(node, d) is >= 0 and var other && open.Neighbor(other, (d + 2) % 4) != node) symmetric = false;
        Check("nav: links are symmetric", symmetric);
        string file = Path.Combine(Path.GetTempPath(), $"npcb-{Guid.NewGuid():N}.nav");
        open.Save(file);
        NavMap again = NavMap.Load(file);
        File.Delete(file);
        Check("nav: save and load", again.Count == open.Count && again.Region.SequenceEqual(open.Region) && again.Clearance.SequenceEqual(open.Clearance) && again.X == 1000 && again.Z == 2000);
        bool refused = false;
        try { _ = new NavMap(0, 0, 25, 2, 1, [1, 1], [0, 0], [5, 0]); } catch (InvalidDataException) { refused = true; }
        Check("nav: a link to a missing cell is refused", refused);
        NavViewMessage view = NavScanner.View(open, new Position(1100, 100, 2100));
        Check("nav: preview covers every cell once", view.Length.Sum(l => l) == open.Count && view.From.Length == view.Kind.Length);
    }
}
