using System.Text.Json;
using GothicRoleplay.Agents;
using GothicRoleplay.Generation;
using GothicRoleplay.Life;
using GothicRoleplay.Relations;

/// <summary>Sheep of a farm: who may take, feed and kill them, and which one follows whom.</summary>
internal static class LivestockChecks
{
    public static void Run(BehaviorContent content, Action<bool, string> check)
    {
        CheckRules(check);
        CheckHerd(check);
        CheckContent(content, check);
    }

    private static void CheckRules(Action<bool, string> check)
    {
        var rules = new LivestockRules();
        var stranger = new Standing(0, Attitude.Neutral);
        var known = new Standing(rules.TakeAt, Attitude.Neutral);
        var friend = new Standing(40, Attitude.Friend);
        var disliked = new Standing(-30, Attitude.Cold);
        var enemy = new Standing(-70, Attitude.Hostile);
        check(!rules.MayTake(stranger) && rules.MayTake(known) && rules.MayTake(friend), "sheep: taken only by somebody the farm knows");
        check(!rules.MayTake(disliked) && !rules.MayTake(enemy) && !rules.MayTake(new Standing(60, Attitude.Attack)), "sheep: not by somebody disliked, nor during a fight");
        check(LivestockRules.MayKill(friend) && !LivestockRules.MayKill(known), "sheep: killed only by a friend");
        check(LivestockRules.MayFeed(disliked) && LivestockRules.MayFeed(stranger) && !LivestockRules.MayFeed(enemy), "sheep: fed by everybody but an enemy");
        check(rules.GainFor(stranger) == 1 && rules.GainFor(disliked) == 1, "sheep: feeding helps a little");
        check(rules.GainFor(new Standing(rules.FeedLimit, Attitude.Neutral)) == 0 && rules.GainFor(friend) == 0, "sheep: feeding alone makes nobody a friend");
    }

    private static void CheckHerd(Action<bool, string> check)
    {
        var herd = new Herd<string, int>();
        check(herd.TryLead("a", 1) && !herd.TryLead("b", 1) && !herd.TryLead("a", 2), "herd: one animal, one player");
        check(herd.LeaderOf("a") == 1 && herd.LeaderOf("b") is null && herd.LedBy(1) == "a", "herd: knows who leads which one");
        check(herd.Release("a") && !herd.Release("a") && herd.TryLead("a", 2), "herd: somebody else can take it after that");
        TimeSpan period = TimeSpan.FromMinutes(30);
        check(herd.IsHungry("a", TimeSpan.Zero, period), "herd: hungry at first");
        herd.Feed("a", TimeSpan.Zero);
        check(!herd.IsHungry("a", TimeSpan.FromMinutes(29), period) && herd.IsHungry("a", period, period) && herd.IsHungry("b", TimeSpan.Zero, period), "herd: every animal gets hungry by itself");
        herd.Forget("a");
        check(herd.Led.Count == 0 && herd.IsHungry("a", TimeSpan.Zero, period), "herd: a dead one is forgotten");
    }

    private static void CheckContent(BehaviorContent content, Action<bool, string> check)
    {
        BeastPack sheep = content.Life.Packs["PACK_SHEEP_LOBART"];
        check(sheep is { Community: "FAC_LOBART", Who: "npc:sheep" }, "sheep: a herd of Lobart");
        check(content.Life.Packs.Values.Where(pack => pack.Who != "npc:sheep").All(pack => pack.Community.Length == 0), "sheep: wolves belong to nobody");
        string[] order = [.. content.Khorinis.Find("npc:sheep")!.Behaviors.Select(behavior => behavior.Tree ?? "")];
        check(order is ["TREE_SHEEP_FLEE", "TREE_SHEEP_FOLLOW", "TREE_SHEEP_LIFE"], "sheep: a wolf matters more than the herder, and grazing least");
        string text = JsonSerializer.Serialize(sheep, GothicRoleplay.Definitions.Json.Options);
        check(JsonSerializer.Deserialize<BeastPack>(text, GothicRoleplay.Definitions.Json.Options) == sheep, "sheep: the editor saves whose herd it is");
    }
}
