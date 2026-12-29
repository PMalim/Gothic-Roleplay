using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.WorldData;

/// <summary>Shared fields that grow while farmers work on them, and the stamina that gathering and crafting use up.</summary>
static class FieldChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        Growth(check);
        Reload(check);
        Workers(content, check);
        Tired(content, check);
        Soil(content, check);
    }

    private static void Soil(BehaviorContent content, Action<string, bool> check)
    {
        ItemField turnips = content.Missions.Fields["FIELD_LOBART_TURNIPS_01"];
        FieldWork work = turnips.Work!;
        double Near(double soil) => Math.Round(new FieldSoil(soil).GrowthIn(work), 3);
        check("Soil: from half the pace to twice", Near(0) == 0.5 && Near(25) == 0.75 && Near(50) == 1 && Near(75) == 1.5 && Near(100) == 2);

        var soil = new FieldSoil();
        soil.Improve(work);
        check("Soil: a round improves it", soil.Value == 50 + work.Gain);
        soil.Age(work, TimeSpan.FromHours(5), isTended: true);
        check("Soil: workers keep it ordinary", soil.Value == work.WorkersKeep);
        soil.Age(work, TimeSpan.FromHours(3), isTended: false);
        check("Soil: without workers it gets worse", soil.Value == 20);
        soil.Age(work, TimeSpan.FromHours(1), isTended: true);
        check("Soil: workers repair it slowly", soil.Value == 30);
        soil.Gathered(work);
        check("Soil: gathering takes from it", soil.Value == 30 - work.WearPerPiece);
        soil.Age(work, TimeSpan.FromHours(500), isTended: false);
        check("Soil: never below zero", soil.Value == 0);
        for (int i = 0; i < 200 && !soil.IsBest; i++)
        {
            soil.Improve(work);
        }

        check("Soil: never above the best", soil.Value == FieldSoil.Best);
        check("Soil: one rested player brings it from ordinary to the best", content.Settings.Stamina.Max / work.Stamina * work.Gain >= 50);

        var job = new FieldJob("x");
        TimeSpan round = TimeSpan.FromSeconds(4);
        check("Work: the first round takes its time", !job.Advance(TimeSpan.Zero, round) && !job.Advance(TimeSpan.FromSeconds(3.9), round));
        check("Work: then round after round", job.Advance(TimeSpan.FromSeconds(4), round) && !job.Advance(TimeSpan.FromSeconds(5), round) && job.Advance(TimeSpan.FromSeconds(8), round));

        check("Work: the hoe is a tool the player can use", content.Items.Find(work.Tool) is { DoesSomething: true, Reusable: true });
        check("Work: and can buy it at Lobart's", content.Markets.Markets.Values.Any(market => market.Items.ContainsKey(work.Tool)));
        float[] first = turnips.Points[0];
        check("Work: only on the field", turnips.DistanceTo(new Position(first[0] + 100, first[1], first[2])) <= work.Reach && turnips.DistanceTo(new Position(0, 0, 0)) > work.Reach);
        check("Work: mistakes are named", work.Problem() is null && (work with { Tool = "" }).Problem() is not null && (work with { Seconds = 0 }).Problem() is not null && (work with { BestGrowth = 0.5 }).Problem() is not null);
    }

    private static ItemField Field(string item, double seconds, params float[] xs) =>
        new() { Item = item, RespawnSeconds = seconds, Points = [.. xs.Select(x => new[] { x, 0, 0 })] };

    private static void Growth(Action<string, bool> check)
    {
        var growth = new FieldGrowth(Field("beet", 600, 0, 100));
        check("Field: full at first", growth is { Count: 2, Grown: 2 });
        growth.Take(1);
        growth.Grow(TimeSpan.FromSeconds(599));
        check("Field: a taken one needs its time", growth.IsGrown(0) && !growth.IsGrown(1));
        growth.Grow(TimeSpan.FromSeconds(1));
        check("Field: and grows back", growth.Grown == 2);
    }

    private static void Reload(Action<string, bool> check)
    {
        var old = new FieldGrowth(Field("beet", 600, 0, 100, 200));
        old.Take(1);
        old.Take(2);
        var next = new FieldGrowth(Field("BEET", 60, 200, 300, 0));
        check("Field: saving the panel does not refill it", next.Continue(old).SequenceEqual([2, -1, 0]) && !next.IsGrown(0) && next.IsGrown(1) && next.IsGrown(2));
        next.Grow(TimeSpan.FromSeconds(60));
        check("Field: a shorter time counts at once", next.Grown == 3);
        check("Field: another plant starts anew", new FieldGrowth(Field("herb", 60, 100)).Continue(old).SequenceEqual([-1]));
    }

    private static void Workers(BehaviorContent content, Action<string, bool> check)
    {
        ItemField turnips = content.Missions.Fields["FIELD_LOBART_TURNIPS_01"];
        Resident[] farmers = [.. FieldCheck.WorkersOf(turnips, content.Khorinis.Residents)];
        check("Field: Vino keeps the turnips growing", farmers.Select(farmer => farmer.Key).SequenceEqual(["bau_952_vino"]));
        check("Field: every step of his work is on the field", farmers.Single().Day
            .Where(task => task.Activity == "ITMI_RAKE" && turnips.Covers(task.Position)).SelectMany(task => task.Steps)
            .All(step => step.At is not { } at || turnips.Covers(new Position(at.X, at.Y, at.Z))));
        check("Field: Mirka keeps her herbs", FieldCheck.WorkersOf(content.Missions.Fields["FIELD_MIRKA_HERBS"], content.Khorinis.Residents).Single().Name == "Mirka");
        check("Field: who counts as a worker", turnips.IsWorker("x", "BAU", "FAC_LOBART") && !turnips.IsWorker("x", "MIL", "FAC_GUARDS"));

        var lonely = new MissionBook { Fields = { ["a"] = new ItemField { Item = "x", Workers = ["KDW"], Points = [[0, 0, 0]] }, ["b"] = new ItemField { Item = "x", Points = [[0, 0, 0]] } } };
        check("Field: a warning when nobody works there", FieldCheck.Warnings(lonely, content.Khorinis.Residents).Single().Contains("'a'", StringComparison.Ordinal));
    }

    private static void Tired(BehaviorContent content, Action<string, bool> check)
    {
        var stamina = new Stamina(10, 100);
        check("Stamina: spent only when there is enough", !stamina.TrySpend(11, 3) && stamina.TrySpend(4, 3) && stamina.Value == 6);
        stamina.Rest(3, 2);
        check("Stamina: no rest right after the work", stamina.Value == 6);
        stamina.Rest(2, 2);
        check("Stamina: then it comes back", stamina.Value == 10);
        stamina.Change(500);
        check("Stamina: never over the limit", stamina.Value == 100 && stamina.TrySpend(150, 0) && stamina.Value == 0);
        stamina.Limit(50);
        stamina.Refill();
        check("Stamina: a new limit", stamina.Value == 50);

        StaminaRules rules = content.Settings.Stamina;
        check("Stamina: the turnips for Lobart fit in one day of work", content.Missions.Find("MIS_LOBART_TURNIPS")!.Needs["ITPL_BEET"] * rules.Gather <= rules.Max);
        check("Stamina: every recipe can be made", content.Items.Recipes.Values.All(recipe => rules.CostOf(recipe) <= rules.Max));

        var user = new FakeItemUser();
        foreach (ItemEffect effect in content.Items.Find("ITFO_BREAD")!.Effects)
        {
            effect.Apply(user, "ITFO_BREAD", content.Items);
        }

        check("Stamina: bread helps", user.Log.Contains("st15") && content.Items.Find("ITFO_BREAD")!.Describe(content.Items).Contains("Stamina|+15"));
    }
}
