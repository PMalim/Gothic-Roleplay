using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

/// <summary>The mission journal the player sees.</summary>
public sealed partial class Gamemode
{
    /// <summary>Marks a goal that is not an item (client: player/missions/data.nut).</summary>
    private const string NoItem = "-";

    private void MissionsChanged(Player player, PlayerCharacter character)
    {
        SavePlayer(player, character);
        SendMissions(player);
    }

    private void SendMissions(Player player)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        (string Id, MissionDefinition Mission, bool IsDone)[] shown =
        [
            .. ActiveMissions(character).Select(item => (item.Id, item.Mission, false)),
            .. character.Missions.Done.Where(id => !character.Missions.IsActive(id) && Book.Find(id) is not null).Select(id => (id, Book.Find(id)!, true)),
        ];

        server.Network.Send(player, new MissionsMessage(
            [.. shown.Select(item => item.Id)],
            [.. shown.Select(item => item.Mission.Title)],
            [.. shown.Select(item => NameOf(Talks.GiverOf(item.Id)))],
            [.. shown.Select(item => item.IsDone ? item.Mission.JournalDone : item.Mission.Journal)],
            [.. shown.Select(item => item.IsDone ? "" : GoalText(player, character, item.Id, item.Mission))],
            [.. shown.Select(item => RewardText(item.Mission.Reward))],
            [.. shown.Select(item => item.IsDone)]));
        ShowFinds(player);
    }

    private string GoalText(Player player, PlayerCharacter character, string id, MissionDefinition mission) =>
        string.Join('\n', MissionGoals.Of(id, mission, new GoalView(this, player, character), TitleOf)
            .Select(goal => $"{(goal.Item.Length > 0 ? goal.Item : NoItem)}|{goal.Name.Replace('|', '/')}|{goal.Have}|{goal.Need}"));

    private string RewardText(MissionReward reward)
    {
        var parts = new List<string>();
        if (reward.Gold > 0)
        {
            parts.Add(Tr($"gold x{reward.Gold}"));
        }

        if (reward.Experience > 0)
        {
            parts.Add(Tr($"experience {reward.Experience}"));
        }

        parts.AddRange(reward.Items.Select(item => $"{TitleOf(item.Key)} x{item.Value}"));
        return parts.Count > 0 ? Tr($"Reward: {string.Join(", ", parts)}") : "";
    }

    private string NameOf(string npc)
    {
        NpcAgent? agent = director.Agents.FirstOrDefault(agent => NpcKey.Matches(agent.Key, npc));
        return agent is null ? "" : director.Fallen.Contains(agent.Key) ? Tr($"{agent.Name} (dead)") : agent.Name;
    }
}
