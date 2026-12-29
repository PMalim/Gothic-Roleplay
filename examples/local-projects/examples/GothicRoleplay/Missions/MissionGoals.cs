using GothicRoleplay.Rules;

namespace GothicRoleplay.Missions;

/// <summary>One goal in the journal. Item is empty when the goal is not an item.</summary>
public sealed record MissionGoal(string Item, string Name, int Have, int Need)
{
    public bool IsDone => Have >= Need;
}

/// <summary>Progress of a mission. The player's memory keeps kills and tasks, their inventory the items.</summary>
public static class MissionGoals
{
    /// <summary>Beginning of the names of facts that disappear with the mission.</summary>
    public static string FactsOf(string mission) => $"mission:{mission}:";

    public static string KillsFact(string mission, MissionKills kills) => $"{FactsOf(mission)}kills:{kills.Target}";

    public static string CraftsFact(string mission, MissionCraft craft) => $"{FactsOf(mission)}crafts:{craft.Recipe}";

    /// <summary>
    /// Beginning of the names of facts about hidden things. They stay when the mission is abandoned, so the same thing
    /// cannot be picked up again and again.
    /// </summary>
    public static string FindsOf(string mission) => $"find:{mission}:";

    public static string FoundFact(string mission, int index) => $"{FindsOf(mission)}{index}:taken";

    public static string GuardFact(string mission, int index) => $"{FindsOf(mission)}{index}:guard";

    /// <param name="titleOf">Name of an item from the game.</param>
    public static IReadOnlyList<MissionGoal> Of(string id, MissionDefinition mission, IGoalView player, Func<string, string> titleOf) =>
    [
        .. mission.Needs.Select(need => new MissionGoal(need.Key, titleOf(need.Key), HaveOf(id, mission, need.Key, need.Value, player), need.Value)),
        .. mission.Kills.Select(kills => new MissionGoal("", kills.Name, Math.Min(player.Recall(KillsFact(id, kills)), kills.Count), kills.Count)),
        .. mission.Crafts.Select(craft => new MissionGoal("", craft.Name, Math.Min(player.Recall(CraftsFact(id, craft)), craft.Count), craft.Count)),
        .. mission.Tasks.Select(task => new MissionGoal("", task.Value, player.TimesSaid(task.Key) > 0 ? 1 : 0, 1)),
    ];

    public static bool AreMet(string id, MissionDefinition mission, IGoalView player) =>
        Of(id, mission, player, item => item).All(goal => goal.IsDone);

    /// <summary>A hidden thing has to be found: the same one bought somewhere does not count.</summary>
    private static int HaveOf(string id, MissionDefinition mission, string item, int need, IGoalView player)
    {
        int have = Math.Min(player.AmountOf(item), need);
        int[] hidden = [.. Enumerable.Range(0, mission.Finds.Count).Where(index => mission.Finds[index].Item.Equals(item, StringComparison.OrdinalIgnoreCase))];
        return hidden.Length == 0 ? have : Math.Min(have, hidden.Count(index => player.Recall(FoundFact(id, index)) > 0));
    }

    /// <summary>Whether the victim counts towards the goal.</summary>
    public static bool Counts(MissionKills kills, string key, string profession, string faction) =>
        NpcKey.Matches(key, kills.Target)
        || kills.Target.Equals(profession, StringComparison.OrdinalIgnoreCase)
        || kills.Target.Equals(faction, StringComparison.OrdinalIgnoreCase);
}
