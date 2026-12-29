using System.Text.Json;
using GothicOnline;
using GothicRoleplay.Areas;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Missions;
using GothicRoleplay.Relations;
using GothicRoleplay.Rules;
using GothicRoleplay.Storage;

/// <summary>Land drawn on the map: borders, fields and visits of beasts.</summary>
internal static class AreaChecks
{
    public static void Run(BehaviorContent content, string behaviors, Action<bool, string> check)
    {
        CheckShape(check);
        CheckBorders(check);
        CheckPlan(check);
        CheckRules(check);
        CheckMistakes(behaviors, check);
        CheckContent(content, check);
    }

    private static Area Square(float size, string community = "", string inside = "") =>
        new() { Name = "x", Community = community, Inside = inside, Shape = [[0, 0], [size, 0], [size, size], [0, size]] };

    private static void CheckShape(Action<bool, string> check)
    {
        List<float[]> corner = [[0, 0], [100, 0], [100, 100], [50, 100], [50, 50], [0, 50]];
        check(AreaShape.Contains(corner, 20, 20) && AreaShape.Contains(corner, 80, 80) && !AreaShape.Contains(corner, 20, 80), "area: a bent outline");
        check(AreaShape.SizeOf(corner) == 7500, "area: its surface");
        check(Math.Abs(AreaShape.DistanceToEdge(corner, 200, 50) - 100) < 0.001, "area: distance to the edge");
        Area cellar = Square(100) with { MaxY = -50 };
        check(cellar.Contains(new Position(50, -60, 50)) && !cellar.Contains(new Position(50, 0, 50)), "area: heights tell storeys apart");
    }

    private static void CheckBorders(Action<bool, string> check)
    {
        Dictionary<string, CommunityDef> communities = new()
        {
            ["farm"] = new() { Territory = [new() { X = 5000, Z = 5000, Radius = 9000 }] },
            ["camp"] = new() { Territory = [new() { X = 0, Z = 0, Radius = 1000 }] },
        };
        var book = new AreaBook { Areas = { ["border"] = Square(10000, "farm"), ["field"] = Square(500, "", "border") } };
        string At(float x, float z, string current = "") => Territories.Find(communities, new Position(x, 0, z), current, book);
        check(At(9000, 9000) == "farm" && At(-1500, 5000) == "", "border: the outline replaces the circle");
        check(At(100, 100) == "camp", "border: a small camp still wins");
        check(At(10300, 5000, "farm") == "farm" && At(10300, 5000) == "", "border: the edge does not flicker");
        check(book.CommunityOf(book.Areas["field"]) == "farm", "area: belongs to whom the land around belongs");
    }

    private static void CheckPlan(Action<bool, string> check)
    {
        var night = new BeastVisit { Hours = ["20:00", "04:00"], Chance = 0.5 };
        double luck = 0.4;
        var plan = new VisitPlan(() => luck);
        check(!plan.IsTime(night, 19 * 60) && !plan.IsTime(night, 20 * 60), "visit: not before its hour");
        check(!plan.IsTime(night, 23 * 60) && plan.IsTime(night, 23 * 60 + 12) && plan.IsTime(night, 60), "visit: at the drawn minute, also past midnight");
        plan.Done();
        check(!plan.IsTime(night, 120) && !plan.IsTime(night, 12 * 60), "visit: once in a night");
        luck = 0.6;
        check(!plan.IsTime(night, 20 * 60) && !plan.IsTime(night, 239), "visit: not every night");
        luck = 0;
        check(!plan.IsTime(night, 12 * 60) && plan.IsTime(night, 3 * 60), "visit: a server started at night draws too");
        var always = night with { Hours = ["08:00", "08:00"], Chance = 1 };
        plan = new VisitPlan(() => 0);
        check(plan.IsTime(always, 100), "visit: the same hours mean the whole day");
        plan.Done();
        check(!plan.IsTime(always, 470) && plan.IsTime(always, 480), "visit: and the next one is the next day");
    }

    private static void CheckRules(Action<bool, string> check)
    {
        Requirement Read(string json) => JsonSerializer.Deserialize<Requirement>(json, Json.Options)!;
        var story = new FakeStory();
        story.Beasts.Add("wolves");
        check(Read("""{"beasts": "wolves"}""").IsMet(story) && !Read("""{"beasts": "bears"}""").IsMet(story), "rule: beasts are here");
        check(!Read("""{"bounty": "wolves"}""").IsMet(story), "rule: nothing to pay for");
        StoryActions pay = JsonSerializer.Deserialize<StoryActions>("""{"payBounty": ["wolves", "bears"]}""", Json.Options)!;
        check(!pay.IsPossible(story), "rule: no pay without a kill");
        story.Facts[BeastVisit.BountyFact("Wolves")] = 2;
        check(Read("""{"bounty": ["bears", "wolves"]}""").IsMet(story) && pay.IsPossible(story), "rule: a kill waits for the pay");
        pay.Run(story);
        check(!Read("""{"bounty": "wolves"}""").IsMet(story), "rule: paid once");
        story.Areas.Add("field");
        check(Read("""{"area": "field"}""").IsMet(story), "rule: stands in the area");
    }

    private static void CheckMistakes(string behaviors, Action<bool, string> check)
    {
        ContentSet good = ContentSet.FromDirectory(behaviors);
        string text = good.Find(AreaBook.FileName)!;
        bool Fails(string from, string to, string part)
        {
            string changed = text.Replace(from, to, StringComparison.Ordinal);
            try
            {
                BehaviorContent.Load(good.With(AreaBook.FileName, changed));
                return false;
            }
            catch (InvalidDataException error)
            {
                return changed != text && error.Message.Contains(part, StringComparison.Ordinal);
            }
        }

        check(Fails("\"inside\": \"AREA_LOBART_FARM\"", "\"inside\": \"nowhere\"", "nowhere"), "areas.json: an unknown area around");
        check(Fails("\"inside\": \"AREA_LOBART_FARM\"", "\"inside\": \"AREA_LOBART_FIELD_01\"", "itself"), "areas.json: an area inside itself");
        check(Fails("npc:wolf", "npc:wilq", "npc:wilq"), "areas.json: an unknown beast");
        check(Fails("\"20:00\"", "\"late\"", "hours"), "areas.json: a wrong hour");
        check(Fails("\"VISIT_LOBART_WOLVES\":", "\"other\":", "VISIT_LOBART_WOLVES"), "areas.json: a dialogue needs the visit");
        check(Fails("\"AREA_LOBART_FIELD_01\":", "\"other\":", "AREA_LOBART_FIELD_01"), "areas.json: a field needs its area");
        ContentSet old = good.With(AreaBook.FileName, null);
        check(!old.Paths.Contains(AreaBook.FileName), "areas.json: may be missing in old content");
    }

    private static void CheckContent(BehaviorContent content, Action<bool, string> check)
    {
        ItemField turnips = content.Missions.Fields["FIELD_LOBART_TURNIPS_01"];
        check(turnips.Land is { Name: "Pole 1" } && turnips.Points.TrueForAll(point => turnips.IsWorkedFrom(new Position(point[0], point[1], point[2]))), "areas.json: the turnips lie on the field");
        foreach (string number in new[] { "2", "3" })
        {
            ItemField more = content.Missions.Fields["FIELD_LOBART_TURNIPS_0" + number];
            check(more is { Item: "ITPL_BEET", Owner: "FAC_LOBART", Work.Tool: "ITMI_RAKE" } && more.Land?.Name == "Pole " + number, $"areas.json: field {number} grows turnips and can be hoed");
            check(more.Points.Count >= 25 && more.Points.TrueForAll(point => more.IsWorkedFrom(new Position(point[0], point[1], point[2]))), $"areas.json: the turnips lie on field {number}");
            check(FieldCheck.WorkersOf(more, content.Khorinis.Residents).Any(), $"areas.json: somebody works on field {number}");
        }

        check(!turnips.IsWorkedFrom(new Position(14678, 1642, -13418)), "areas.json: nobody hoes at home");
        check(content.Areas.CommunityOf(content.Areas.Areas["AREA_LOBART_FIELD_01"]) == "FAC_LOBART", "areas.json: Lobart owns the field");
        check(Territories.Find(content.Settings.Communities, new Position(13900, 1760, -17200), areas: content.Areas) == "FAC_LOBART", "areas.json: the farm has a border");
        check(content.Areas.Visits.All(visit => visit.Visit.Who.Keys.All(who => content.Khorinis.Find(who) is not null)), "areas.json: beasts exist");
    }
}
