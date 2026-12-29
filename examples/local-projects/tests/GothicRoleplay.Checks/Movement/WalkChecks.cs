using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Agents.Walking;
using GothicRoleplay.Generation;
using GothicRoleplay.Nav;

/// <summary>NPC without a host walk step by step, and only those stuck for long outside a fight are moved.</summary>
static class WalkChecks
{
    public static void Run(Action<string, bool> check, string farmScan, BehaviorContent content)
    {
        Steps(check);
        Waypoints(check);
        Farm(check, farmScan, content);
        Khorinis(check, content);
        Stuck(check);
    }

    private static void Khorinis(Action<string, bool> check, BehaviorContent content)
    {
        // Everybody can walk to every place of the day plan, in steps, without a jump.
        int walks = 0, lost = 0, lonely = 0;
        float farthest = 0;
        foreach (GothicRoleplay.WorldData.Resident resident in content.Khorinis.Residents)
        {
            Position[] posts = [.. Enumerable.Range(0, 24).Select(hour => resident.TaskAt(hour * 60).Position).Distinct()];
            for (int i = 1; i < posts.Length; i++)
            {
                walks++;
                IReadOnlyList<Position> road = WayNet.Khorinis.Between(posts[i - 1], posts[i]);
                if (road.Count == 0) { lost++; continue; }
                float off = Math.Max(NavRouter.Flat(posts[i - 1], road[0]), NavRouter.Flat(posts[i], road[^1]));
                farthest = Math.Max(farthest, off);
                if (off > 1500) lonely++;
            }
        }

        Console.WriteLine($"Waypoints: {WayNet.Khorinis.Count} points, {walks} walks of residents, {lost} without a road, {lonely} far from it (at most {farthest:0} cm)");
        check("ways: every resident reaches every post", walks > 300 && lost == 0);
        check("ways: posts lie at the roads", lonely == 0);
    }

    private static void Steps(Action<string, bool> check)
    {
        var path = new WalkPath(new Position(0, 90, 0), [new Position(300, 90, 0), new Position(300, 90, 400)]);
        check("walk: a step along the first leg", path.Advance(100) == new Position(100, 90, 0));
        check("walk: a step around the corner", path.Advance(300) == new Position(300, 90, 100) && !path.IsDone);
        check("walk: the end is the last point", path.Advance(5000) == new Position(300, 90, 400) && path.IsDone);
        check("walk: nothing beyond the end", path.Advance(100) == new Position(300, 90, 400));
    }

    private static void Waypoints(Action<string, bool> check)
    {
        // The nearest waypoints lie behind the start and behind the goal: nobody goes back to them.
        Position[] road = [new(-100, 0, 0), new(500, 0, 0), new(1000, 0, 0), new(1600, 0, 0)];
        WalkPath path = WalkPath.AlongWaypoints(new Position(0, 0, 0), road, new Position(1500, 0, 0));
        check("walk: starts forward", path.Advance(10).X > 0);
        path.Advance(1480);
        check("walk: does not pass the goal", !path.IsDone && path.At.X < 1500);
        check("walk: ends at the goal", path.Advance(100) == new Position(1500, 0, 0));
        WalkPath free = WalkPath.AlongWaypoints(new Position(0, 0, 0), road, new Position(1500, 0, 0));
        check("walk: a free spot is a waypoint", free.FirstBeyond(125) == new Position(500, 0, 0) && free.FirstBeyond(9000) is null);
    }

    private static void Farm(Action<string, bool> check, string farmScan, BehaviorContent content)
    {
        NavMap farm = NavMap.Load(farmScan);
        var router = new NavRouter { Map = farm, Allowance = TimeSpan.FromMinutes(1) };
        Place yard = content.Places.Find("PLACE_FARM_YARD")!, row = content.Places.Find("PLACE_FARM_ROW_01")!;
        router.Find(yard.Center, row.Center, null, TimeSpan.Zero, out NavRoute? route);
        WalkPath path = WalkPath.OnGrid(yard.Center, route!);
        Position before = path.At;
        float longest = 0;
        int outside = 0, steps = 0;
        while (!path.IsDone && ++steps < 10000)
        {
            Position at = path.Advance(126);
            longest = Math.Max(longest, NavRouter.Flat(before, at));
            if (farm.Under(at) < 0) outside++;
            before = at;
        }

        check("walk: no jump on the farm", longest < 127 && steps > 5);
        check("walk: always above the floor", outside == 0);
        check("walk: arrives at the row", NavRouter.Flat(path.At, row.Center) < 60);
    }

    private static void Stuck(Action<string, bool> check)
    {
        TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
        var watch = new StuckWatch();
        var spot = new Position(0, 0, 0);
        watch.Failed(spot, At(0));
        watch.Failed(new Position(40, 0, 0), At(5));
        check("stuck: too early", !watch.IsLongerThan(At(15), At(16)));
        watch.Failed(spot, At(16));
        check("stuck: long enough in one place", watch.IsLongerThan(At(15), At(16)) && !watch.IsLongerThan(At(20), At(16)));
        watch.Failed(new Position(400, 0, 0), At(20));
        check("stuck: moved on, so counted anew", watch.Failures == 1 && !watch.IsLongerThan(At(15), At(60)));
        watch.Clear();
        check("stuck: arrived", watch.Failures == 0);
    }
}
