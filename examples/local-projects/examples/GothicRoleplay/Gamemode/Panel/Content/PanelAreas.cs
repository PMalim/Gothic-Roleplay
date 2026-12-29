using System.Text.Json;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay;

/// <summary>Panel: land drawn on the map, the ground under it and visits of beasts.</summary>
public sealed partial class Gamemode
{
    private const int MostGroundPoints = 500;
    private const int VisitTries = 20;
    private static readonly TimeSpan VisitPause = TimeSpan.FromMilliseconds(300);

    private void AddAreaRoutes(PanelRoutes routes)
    {
        routes.Get("/api/areas", async _ => await game.Ask(DescribeAreas));
        routes.Post("/api/areas/ground", request => Task.FromResult<object?>(new { heights = GroundUnder(request) }));
        routes.Post("/api/areas/beasts", async request =>
        {
            string id = request.DemandText("id");
            // An area saved a moment ago is still being loaded.
            for (int i = 0; i < VisitTries && await game.Ask(() => (object?)AreaBook.FindVisit(id)) is null; i++)
            {
                await Task.Delay(VisitPause);
            }

            await game.Do(() =>
            {
                if (AreaBook.FindVisit(id) is null)
                {
                    throw new PanelException(Tr("There is no such visit. Save the area first."));
                }

                if (!beastVisits.Bring(id, server.Clock.Elapsed))
                {
                    throw new PanelException(Tr("They are already here, or there is nothing to stand on in this area."));
                }

                Report(request, Tr($"beasts: {id}"));
            });
            return null;
        });
    }

    private object DescribeAreas() => new
    {
        visits = beastVisits.Describe(server.Clock.Elapsed).ToDictionary(
            visit => visit.Id,
            visit => new { visit.Alive, visit.Count, minutes = Math.Max(0, (int)Math.Ceiling(visit.LeavesIn.TotalMinutes)) }),
        // Until somebody draws a border, a community has circles from the settings.
        circles = director.Content.Settings.Communities
            .Where(community => !AreaBook.BordersOf(community.Key).Any())
            .SelectMany(community => community.Value.Territory.Select(circle => new { community = community.Key, name = community.Value.Label, circle.X, circle.Z, circle.Radius }))
            .ToArray(),
    };

    /// <summary>The level nearest to "near" under every point; null: there is nothing to stand on.</summary>
    private int?[] GroundUnder(PanelRequest request)
    {
        JsonElement points = request.Demand("points");
        if (points.ValueKind != JsonValueKind.Array || points.GetArrayLength() > MostGroundPoints || request.Demand("near") is not { ValueKind: JsonValueKind.Number } near)
        {
            throw new PanelException(Tr("Wrong points."));
        }

        double wanted = near.GetDouble();
        return
        [
            .. points.EnumerateArray().Select(point =>
            {
                if (point.ValueKind != JsonValueKind.Array || point.GetArrayLength() != 2 || !point[0].TryGetSingle(out float x) || !point[1].TryGetSingle(out float z))
                {
                    throw new PanelException(Tr("Wrong points."));
                }

                IReadOnlyList<short> levels = heights.Value?.LevelsAt(x, z) ?? [];
                return levels.Count == 0 ? (int?)null : levels.MinBy(level => Math.Abs(level - wanted));
            }),
        ];
    }
}
