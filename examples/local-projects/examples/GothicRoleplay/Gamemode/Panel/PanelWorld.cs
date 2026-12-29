using System.Diagnostics;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.WorldData.Relief;

namespace GothicRoleplay;

/// <summary>Panel: the map, live positions, game time, the journal.</summary>
public sealed partial class Gamemode
{
    private readonly DateTimeOffset startedAt = DateTimeOffset.Now;
    private Lazy<HeightMap?> heights = null!;

    private string MapDirectory => Path.Combine(Path.GetDirectoryName(contentDirectory)!, "Panel", "map");

    private void FindHeights()
    {
        string file = Path.Combine(MapDirectory, HeightMap.FileName);
        heights = new Lazy<HeightMap?>(() => File.Exists(file) ? HeightMap.Load(file) : null);
    }

    private void AddWorldRoutes(PanelRoutes routes)
    {
        routes.Get("/api/live", async _ => await game.Ask(DescribeWorld));
        routes.Get("/api/map", _ => Task.FromResult<object?>(new { frame = heights.Value?.Frame }));
        routes.Get("/api/map.png", _ => Task.FromResult<object?>(ReadPicture()));
        routes.Get("/api/heights", request => Task.FromResult<object?>(new
        {
            levels = heights.Value?.LevelsAt(request.QueryNumber("x"), request.QueryNumber("z")) ?? [],
        }));
        routes.Get("/api/log", request => Task.FromResult<object?>(new { entries = journal.After((long)request.QueryNumber("after")) }));
        routes.Post("/api/time", async request =>
        {
            int minutes = MinutesOf(request.DemandText("time"));
            await game.Do(() =>
            {
                server.SetTime(new GameTime(minutes / 60 % 24, minutes % 60));
                Report(request, Tr($"game time {request.Text("time")}"));
            });
            return null;
        });
        routes.Post("/api/announce", async request =>
        {
            string text = PlainText.Clean(request.DemandText("text"), SpeechLength);
            await game.Do(() =>
            {
                foreach (Player player in server.Players)
                {
                    player.SendMessage(ColorRgb.Gold, Tr($"Announcement: {text}"));
                }

                Report(request, Tr($"announcement: {text}"));
            });
            return null;
        });
    }

    private PanelFile ReadPicture()
    {
        string file = Path.Combine(MapDirectory, HeightMap.PictureName);
        return File.Exists(file) ? new PanelFile(File.ReadAllBytes(file), "image/png") : throw new PanelException(Tr("The map picture is missing."), 404);
    }

    private static int MinutesOf(string time)
    {
        try
        {
            return Schedule.ParseMinutes(time);
        }
        catch (FormatException error)
        {
            throw new PanelException(error.Message);
        }
    }

    private object DescribeWorld() => new
    {
        canRestart = CanRestart,
        time = server.Time.ToString(),
        startedAt,
        memory = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024),
        hasDatabase = store is not null,
        world = director.Content.Settings.World,
        players = server.Players.Select(DescribeOnMap).OfType<object>().ToArray(),
        npcs = director.Agents.Select(DescribeOnMap).ToArray(),
    };

    private object DescribeOnMap(NpcAgent agent) => new
    {
        i = agent.Index,
        key = agent.Key,
        name = agent.Name,
        label = agent.Spec.Label,
        faction = agent.Faction,
        color = ColorOf(agent.Faction),
        x = MathF.Round(agent.Position.X),
        y = MathF.Round(agent.Position.Y),
        z = MathF.Round(agent.Position.Z),
        isAlive = agent.IsAlive,
        isFallen = director.Fallen.Contains(agent.Key),
        isOwn = agent.Spec.Resident.IsCustom,
        activity = agent.Activity,
        health = agent.Health,
        maxHealth = agent.MaxHealth,
        isHosted = agent.Hosted,
        tree = agent.CustomLabel,
    };

    /// <summary>Null when the player is just leaving.</summary>
    private object? DescribeOnMap(Player player)
    {
        try
        {
            Position at = player.Position;
            return new
            {
                id = player.Id.Value,
                name = player.Name,
                x = MathF.Round(at.X),
                y = MathF.Round(at.Y),
                z = MathF.Round(at.Z),
                angle = player.Angle.Degrees,
                health = player.Health,
                maxHealth = player.MaxHealth,
                isAlive = player.IsSpawned && !player.IsDead,
                ping = (int)player.Ping.TotalMilliseconds,
                world = player.World.Value,
            };
        }
        catch (Exception error) when (error is GothicApiException or ObjectDisposedException or KeyNotFoundException)
        {
            return null;
        }
    }

    private string ColorOf(string faction)
    {
        int[] color = director.Content.Settings.Colors.GetValueOrDefault(faction) ?? [];
        return color.Length == 3 ? $"#{color[0]:X2}{color[1]:X2}{color[2]:X2}" : "#D2D2D2";
    }
}
