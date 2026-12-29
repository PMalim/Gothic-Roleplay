using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

/// <summary>Taking, handing in and abandoning missions. Actions of dialogues start and end them.</summary>
public sealed partial class Gamemode
{
    private bool TryStart(Player player, PlayerCharacter character, string id, bool again)
    {
        if (Book.Find(id) is not { } mission || !MissionSteps.Start(character, id, mission, again))
        {
            return false;
        }

        server.Log($"Mission: {player.Name} takes '{mission.Title}'");
        MissionsChanged(player, character);
        Notify(player, Tr($"New mission: {mission.Title}"));
        return true;
    }

    private bool TryFinish(Player player, PlayerCharacter character, NpcAgent agent, string id)
    {
        using var _ = causes.Begin("mission", id);
        if (Book.Find(id) is not { } mission
            || !character.Missions.IsActive(id)
            || !MissionGoals.AreMet(id, mission, new GoalView(this, player, character))
            || !ledgers.TryGetValue(player.Id, out ItemLedger? ledger)
            || !ledger.TryTakeAll(mission.Needs))
        {
            return false;
        }

        foreach ((string item, int amount) in mission.Needs)
        {
            player.Inventory.Remove(new ItemInstance(item), amount);
        }

        MissionSteps.Finish(character, id);
        Reward(player, character, agent, mission.Reward);
        server.Log($"Mission: {player.Name} finishes '{mission.Title}'");
        MissionsChanged(player, character);
        Notify(player, Tr($"Mission complete: {mission.Title}. {RewardText(mission.Reward)}"));
        return true;
    }

    private void Reward(Player player, PlayerCharacter character, NpcAgent agent, MissionReward reward)
    {
        if (reward.Gold > 0)
        {
            GiveItem(player, Gold, reward.Gold);
        }

        foreach ((string item, int amount) in reward.Items)
        {
            GiveItem(player, item, amount);
        }

        NpcIdentity giver = director.IdentityOf(agent);
        character.Relations.Reward(giver, reward.Affinity, reward.Reputation, director.Content.Settings);
        ShareReputation(character, giver.Community, reward.Reputation);
        Earn(player, reward.Experience);
    }

    /// <summary>The player drops the mission in the journal: whoever gave it will remember.</summary>
    private void AbandonMission(Player player, string id)
    {
        if (!TryCharacter(player, out PlayerCharacter? character) || !Drop(player, character, id))
        {
            return;
        }

        string giverKey = Talks.GiverOf(id);
        if (director.Agents.FirstOrDefault(agent => NpcKey.Matches(agent.Key, giverKey)) is { } giver)
        {
            using var _ = causes.Begin("mission", id);
            Settings settings = director.Content.Settings;
            character.Relations.Reward(director.IdentityOf(giver), settings.Relations.AbandonMission, 0, settings);
            SavePlayer(player, character);
        }
    }

    private bool Drop(Player player, PlayerCharacter character, string id)
    {
        if (!character.Missions.Abandon(id))
        {
            return false;
        }

        character.Memory.ForgetAll(MissionGoals.FactsOf(id));
        MissionsChanged(player, character);
        Notify(player, Tr($"Abandoned mission: {Book.Find(id)?.Title ?? id}"));
        return true;
    }
}
