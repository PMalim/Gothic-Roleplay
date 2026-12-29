using GothicRoleplay.Panel.Http;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Bans: a list in player-data/bans.json, checked whenever somebody joins the server.</summary>
public sealed partial class Gamemode
{
    private const int LongestBanHours = 24 * 365 * 10;
    private BanBook bans = null!;

    private void StartBans() =>
        bans = BanBook.Load(Path.Combine(Path.GetDirectoryName(contentDirectory)!, "player-data", "bans.json"));

    private PlayerTrace TraceOf(Player player) =>
        new(identityKeys.GetValueOrDefault(player.Id) ?? KeyFor(player), player.Uid, player.Serial, player.IpAddress);

    /// <summary>Kicks a banned player out before they enter the world.</summary>
    private bool TurnAway(Player player)
    {
        if (bans.Find(TraceOf(player), DateTimeOffset.Now) is not { } ban)
        {
            return false;
        }

        server.Log($"Ban: {player.Name} cannot join ({ban.Reason}).");
        server.Run(async () =>
        {
            // The join event has to end before the connection does.
            await server.NextTick();
            if (player.IsValid)
            {
                player.Kick(TextOf(ban));
            }
        });
        return true;
    }

    private static string TextOf(Ban ban)
    {
        string end = ban.Until is { } until ? Tr($"until {until.ToLocalTime():dd.MM.yyyy HH:mm}") : Tr("for good");
        return ban.Reason.Length > 0 ? Tr($"Banned {end}: {ban.Reason}") : Tr($"Banned {end}.");
    }

    private void AddBanRoutes(PanelRoutes routes)
    {
        routes.Get("/api/bans", async _ => await game.Ask(() => new
        {
            bans = bans.All.OrderByDescending(ban => ban.CreatedAt).Select(ban => new
            {
                ban.Id,
                ban.Nickname,
                ban.Reason,
                ban.CreatedAt,
                ban.Until,
                isActive = ban.IsActive(DateTimeOffset.Now),
                hasAddress = ban.Address.Length > 0,
            }).ToArray(),
        }));
        routes.Post("/api/ban", async request =>
        {
            await game.Do(() => AddBan(request));
            return null;
        });
        routes.Post("/api/unban", async request =>
        {
            await game.Do(() =>
            {
                Ban ban = bans.Remove(request.DemandText("id")) ?? throw new PanelException(Tr("This ban no longer exists."), 404);
                Report(request, Tr($"end of the ban: {ban.Nickname}"));
            });
            return null;
        });
    }

    /// <summary>A player on the server (id) or a character from the database (key and name). 0 hours: for good.</summary>
    private void AddBan(PanelRequest request)
    {
        int hours = Math.Clamp(request.Number("hours"), 0, LongestBanHours);
        var ban = new Ban
        {
            Reason = ReasonOf(request),
            CreatedAt = DateTimeOffset.Now,
            Until = hours == 0 ? null : DateTimeOffset.Now.AddHours(hours),
        };

        if (request.Has("id"))
        {
            Player player = PlayerWith(request.Number("id"));
            PlayerTrace trace = TraceOf(player);
            ban = ban with
            {
                Nickname = player.Name,
                Key = trace.Key,
                Uid = trace.Uid,
                Serial = trace.Serial,
                Address = request.Flag("withAddress") ? trace.Address : "",
            };
        }
        else
        {
            ban = ban with { Nickname = request.DemandText("name"), Key = request.DemandText("key") };
        }

        bans.Add(ban);
        foreach (Player player in server.Players.Where(player => ban.Concerns(TraceOf(player))).ToArray())
        {
            player.Kick(TextOf(ban));
        }

        Report(request, $"{ban.Nickname}: {TextOf(ban)}");
    }
}
