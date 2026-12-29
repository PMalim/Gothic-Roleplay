namespace GothicRoleplay.Nav;

/// <summary>
/// Orders a scan from a player's client, puts the rows into a <see cref="NavMap"/>, saves the file and tells which places
/// can be reached. NPCs walk on the farm grid ("farm") (<see cref="NavRouter"/>); a trial scan is only for viewing.
/// </summary>
public sealed partial class NavScanner
{
    public const int Cell = 25;

    private readonly Server server;
    private readonly Func<BehaviorContent> content;
    private readonly string directory;
    private readonly NavRouter router;
    private Job? job;
    private int lastId;

    private sealed class Job(int id, Player player, string name, NavScanStartMessage start)
    {
        public int Id { get; } = id;
        public Player Player { get; } = player;
        public string Name { get; } = name;
        public NavScanStartMessage Start { get; } = start;
        public List<byte> Counts { get; } = [];
        public List<short> Heights { get; } = [];
        public List<byte> Links { get; } = [];
        public int Rows { get; set; }
    }

    public NavScanner(Server server, Func<BehaviorContent> content, NavRouter router, string directory)
    {
        (this.server, this.content, this.router, this.directory) = (server, content, router, directory);
        server.Network.Register<NavScanStartMessage>();
        server.Network.Register<NavViewMessage>();
        server.Network.On<NavScanRowMessage>(Row);
        server.Network.On<NavScanDoneMessage>(Done);
        server.Network.On<NavViewRequestMessage>((player, at) => { if (viewers.Contains(player.Id.Value)) server.Network.Send(player, View(Map, new Position(at.X, at.Y, at.Z))); });
        server.Events.PlayerDisconnected.Subscribe(e =>
        {
            viewers.Remove(e.Player.Id.Value);
            if (job?.Player.Id.Value == e.Player.Id.Value) job = null;
        });
        string file = Path.Combine(directory, "farm.nav");
        if (!File.Exists(file)) return;
        try { Map = router.Map = NavMap.Load(file); server.Log($"Grid: {Map.Count} cells from {file}."); }
        catch (Exception error) when (error is IOException or InvalidDataException) { server.Log($"Grid: {error.Message}"); }
    }

    /// <summary>The last grid: the farm from the file or a fresh scan.</summary>
    public NavMap? Map { get; private set; }

    public string Command(Player player, string? what) => what?.ToLowerInvariant() switch
    {
        "test" => Begin(player, "test", player.Position.X - 500, player.Position.Z - 500, player.Position.X + 500, player.Position.Z + 500, player.Position.Y - 400, player.Position.Y + 600),
        "farm" => BeginFarm(player),
        "stop" => Cancel(),
        "view" => Toggle(player),
        null => Map is null ? Tr("There is no grid yet. /navscan test (10 x 10 m around you), then /navscan farm.") : Report(Map),
        _ => Tr("Usage: /navscan test | farm | stop | view"),
    };

    private string BeginFarm(Player player)
    {
        Place[] places = [.. FarmPlaces()];
        if (places.Length == 0) return Tr("There are no PLACE_FARM_* places in places.json.");
        const float margin = 1500;
        return Begin(player, "farm", places.Min(p => p.X) - margin, places.Min(p => p.Z) - margin, places.Max(p => p.X) + margin, places.Max(p => p.Z) + margin,
            places.Min(p => p.Y) - 800, places.Max(p => p.Y) + 1500);
    }

    private IEnumerable<Place> FarmPlaces() => content().Places.All.Where(p => p.Id.StartsWith("PLACE_FARM_", StringComparison.OrdinalIgnoreCase));

    private string Begin(Player player, string name, float x0, float z0, float x1, float z1, float bottom, float top)
    {
        if (job is not null) return Tr($"The scan '{job.Name}' is already running ({job.Rows}/{job.Start.Height}). /navscan stop ends it.");
        int width = (int)MathF.Ceiling((x1 - x0) / Cell), height = (int)MathF.Ceiling((z1 - z0) / Cell);
        var start = new NavScanStartMessage(++lastId, x0, z0, top, bottom, Cell, width, height);
        job = new Job(lastId, player, name, start);
        server.Network.Send(player, start);
        return Tr($"Scan '{name}': {width * Cell / 100} x {height * Cell / 100} m, {width * height} columns every {Cell} cm. Do not leave the game.");
    }

    private string Cancel()
    {
        if (job is null) return Tr("No scan is running.");
        server.Network.Send(job.Player, new NavScanStartMessage(job.Id, 0, 0, 0, 0, 0, 0, 0));
        job = null;
        return Tr("The scan was stopped; the previous grid stays.");
    }

    private void Row(Player player, NavScanRowMessage row)
    {
        if (job is null || row.Id != job.Id || player.Id.Value != job.Player.Id.Value) return;
        int fields = row.Counts.Sum(c => c);
        if (row.Row != job.Rows || row.Counts.Length != job.Start.Width || fields != row.Heights.Length || fields != row.Links.Length)
        {
            Tell(player, Tr($"Scan stopped: wrong row {row.Row}."));
            Cancel();
            return;
        }
        job.Counts.AddRange(row.Counts); job.Heights.AddRange(row.Heights); job.Links.AddRange(row.Links);
        int before = job.Rows * 10 / job.Start.Height, now = ++job.Rows * 10 / job.Start.Height;
        if (now > before && now < 10) player.SendMessage(new ColorRgb(200, 200, 200), Tr($"Scan: {now * 10}%"));
    }

    private void Done(Player player, NavScanDoneMessage done)
    {
        if (job is not { } finished || done.Id != finished.Id || player.Id.Value != finished.Player.Id.Value) return;
        job = null;
        if (done.Error.Length > 0 || finished.Rows != finished.Start.Height)
        {
            Tell(player, Tr($"The scan failed after {finished.Rows} rows: {(done.Error.Length > 0 ? done.Error : "some rows are missing")}."));
            return;
        }
        try
        {
            NavScanStartMessage s = finished.Start;
            Map = new NavMap(s.X, s.Z, s.Cell, s.Width, s.Height, [.. finished.Counts], [.. finished.Heights], [.. finished.Links]);
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, finished.Name + ".nav");
            Map.Save(file);
            if (finished.Name == "farm") router.Map = Map;
            Tell(player, Tr($"Scan '{finished.Name}' ready: {done.Rays} rays, {done.WorkMs / 1000.0:0.0} s of work ({(done.Rays == 0 ? 0 : done.WorkMs * 1000.0 / done.Rays):0.0} us per ray). File: {file}"));
            Tell(player, Report(Map));
            foreach (int id in viewers)
                if (server.Players.FirstOrDefault(p => p.Id.Value == id) is { } viewer) server.Network.Send(viewer, View(Map, viewer.Position));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Tell(player, Tr($"The scan failed: {error.Message}"));
        }
    }

    private string Report(NavMap map) => Describe(map, FarmPlaces());

    /// <summary>How many cells, how many regions and which places lie outside the largest one.</summary>
    internal static string Describe(NavMap map, IEnumerable<Place> places)
    {
        int main = map.Region.Count(r => r == 0), inside = 0;
        var cut = new List<string>();
        foreach (Place place in places)
        {
            (int i, int j) = map.CellOf(place.X, place.Z);
            if (i < 0 || j < 0 || i >= map.Width || j >= map.Height) continue;
            inside++;
            int node = map.Nearest(new Position(place.X, place.Y, place.Z), 150);
            if (node < 0) cut.Add(place.Id + Tr(" (no cell within 1.5 m)"));
            else if (map.Region[node] != 0) cut.Add(place.Id + Tr(" (cut off)"));
        }
        return Tr($"Grid: {map.Count} cells, main area {main} cells. Places that can be reached: {inside - cut.Count}/{inside}.") + (cut.Count > 0 ? " Problem: " + string.Join(", ", cut) + "." : "");
    }

    private void Tell(Player player, string text)
    {
        server.Log(text);
        // A chat line has a limited length.
        for (int at = 0; at < text.Length; at += 180) player.SendMessage(new ColorRgb(220, 220, 220), text.Substring(at, Math.Min(180, text.Length - at)));
    }
}
