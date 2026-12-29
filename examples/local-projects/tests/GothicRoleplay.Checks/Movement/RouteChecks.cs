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

/// <summary>Routes on the real scan of the farm.</summary>
internal static class RouteChecks
{
    public static void Run(BehaviorContent content, string contentDirectory, CheckThat Check)
    {
        // Routes on the real scan of the farm: every pair of work places, never closer to an obstacle than the grid allows.
        NavMap farm = NavMap.Load(Path.GetFullPath(Path.Combine(contentDirectory, "../Nav/farm.nav")));
        var router = new NavRouter { Map = farm, Allowance = TimeSpan.FromMinutes(1) };
        Place[] places = [.. content.Places.All.Where(p => p.Id.StartsWith("PLACE_FARM_"))];
        var times = new List<double>();
        int found = 0, pairs = 0, unsafeLegs = 0, maxPoints = 0, farEnds = 0;
        var time = TimeSpan.Zero;
        foreach (Place a in places)
            foreach (Place b in places)
            {
                if (a == b) continue;
                pairs++;
                Position from = new(a.X, a.Y, a.Z), to = new(b.X, b.Y, b.Z);
                long began = System.Diagnostics.Stopwatch.GetTimestamp();
                NavAnswer answer = router.Find(from, to, null, time, out NavRoute? route);
                times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds);
                if (answer != NavAnswer.Found) continue;
                found++;
                maxPoints = Math.Max(maxPoints, route!.Points.Count);
                if (NavRouter.Flat(route.Points[^1].At, to) > 60) farEnds++;
                // Sample every leg: each step stays on a walkable cell of the main area.
                Position at = farm.Under(from) == farm.Entry(from) ? from : route.Points[0].At;
                int node = farm.Entry(from);
                foreach (NavPoint point in route.Points)
                {
                    if (node < 0 || (node = farm.Walk(node, at, point.At)) < 0) { unsafeLegs++; break; }
                    at = point.At;
                }
            }
        times.Sort();
        Console.WriteLine($"Routes: {found}/{pairs}, at most {maxPoints} points, average {times.Average():0.00} ms, 95% {times[times.Count * 95 / 100]:0.00} ms, longest {times[^1]:0.0} ms; unsafe legs {unsafeLegs}, ends off the goal {farEnds}");
        Check("nav: a route between every two farm places", found == pairs);
        Check("nav: routes stay on free cells", unsafeLegs == 0);
        Check("nav: routes fit one command", maxPoints < NavRouter.MaxPoints);
        Check("nav: routes end at the place", farEnds == 0);

        // Stuck on the way: the next route goes around that spot, and the detour is forgotten later.
        Place field = places.First(p => p.Id == "PLACE_FARM_ROW_01"), yard = places.First(p => p.Id == "PLACE_FARM_YARD");
        Position f = new(field.X, field.Y, field.Z), y = new(yard.X, yard.Y, yard.Z);
        router.Find(y, f, null, time, out NavRoute? first);
        Position spot = NavRouter.Ahead(first!, y, y, 300);
        router.Block(spot, time);
        router.Find(y, f, null, time, out NavRoute? around);
        float Near(NavRoute route)
        {
            float best = float.MaxValue;
            Position at = y;
            foreach (NavPoint point in route.Points)
            {
                for (int s = 0; s <= 50; s++) best = Math.Min(best, NavRouter.Flat(spot, new Position(at.X + (point.At.X - at.X) * s / 50, 0, at.Z + (point.At.Z - at.Z) * s / 50)));
                at = point.At;
            }
            return best;
        }
        Check("nav: the first route passes the spot", Near(first!) < 30);
        Check("nav: a detour avoids the blocked spot", Near(around!) > 30 && around!.Length < first!.Length + 300);
        router.Find(y, f, null, time + TimeSpan.FromSeconds(30), out NavRoute? later);
        Check("nav: a block expires", Near(later!) < 30);

        Check("nav: the yard sees itself, not the kitchen", router.Clear(y, y) is true && router.Clear(y, new Position(places.First(p => p.Id == "PLACE_FARM_STOVE").X, places.First(p => p.Id == "PLACE_FARM_STOVE").Y, places.First(p => p.Id == "PLACE_FARM_STOVE").Z)) is false);
        Check("nav: no answer outside the scan", router.Find(new Position(0, 0, 0), y, null, time, out _) == NavAnswer.None && router.Clear(new Position(0, 0, 0), y) is null);
        // Lying on a bed (high above the floor cell, or on the bed's own island): the last place on the grid is the way out.
        Place bed = places.First(p => p.Id == "PLACE_FARM_BED_01");
        Position beside = new(bed.X, bed.Y, bed.Z), on = new(bed.X, bed.Y + 400, bed.Z);
        Check("nav: a known place on the grid helps off the grid", router.Find(on, y, beside, time, out NavRoute? up) == NavAnswer.Found && NavRouter.Flat(up!.Points[0].At, beside) < 60);
        var random = new Random(5);
        int strolls = 0;
        for (int i = 0; i < 100; i++) if (router.RandomNear(y, y, 800, random) is { } stroll && router.Find(y, stroll, null, time, out _) == NavAnswer.Found && NavRouter.Flat(y, stroll) < 850) strolls++;
        Check($"nav: strolls lead somewhere reachable ({strolls}/100)", strolls == 100);
        router.Allowance = TimeSpan.Zero;
        router.Find(y, f, null, TimeSpan.FromSeconds(99), out _);
        Check("nav: over the time allowance the answer is later", router.Find(y, f, null, TimeSpan.FromSeconds(99), out _) == NavAnswer.Later);
    }
}
