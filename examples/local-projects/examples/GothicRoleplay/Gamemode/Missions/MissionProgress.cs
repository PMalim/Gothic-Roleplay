using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

/// <summary>Progress of missions: gathered items, the defeated and tasks from conversations.</summary>
public sealed partial class Gamemode
{
    private sealed class GoalView(Gamemode gamemode, Player player, PlayerCharacter character) : IGoalView
    {
        public int AmountOf(string item) => gamemode.AmountOf(player, item);
        public int Recall(string fact) => character.Memory.Recall(fact);

        public int TimesSaid(string dialogue) => DialogueMemory.TimesSaid(character.Memory, dialogue);
    }

    private int AmountOf(Player player, string item) => ledgers.GetValueOrDefault(player.Id)?.AmountOf(item) ?? 0;

    private IEnumerable<(string Id, MissionDefinition Mission)> ActiveMissions(PlayerCharacter character) => character.Missions.Active
        .Select(id => (Id: id, Mission: Book.Find(id)))
        .Where(item => item.Mission is not null)
        .Select(item => (item.Id, item.Mission!));

    private void ItemTaken(Player player, string item)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        int have = AmountOf(player, item);
        foreach ((string id, MissionDefinition mission) in ActiveMissions(character))
        {
            bool isHidden = mission.Finds.Exists(find => find.Item.Equals(item, StringComparison.OrdinalIgnoreCase));
            if (!isHidden && mission.Needs.TryGetValue(item, out int need) && have <= need)
            {
                ShowProgress(player, id, mission, TitleOf(item), have, need);
            }
        }
    }

    private void Killed(Player player, NpcAgent victim)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        bool isCounted = false;
        foreach ((string id, MissionDefinition mission) in ActiveMissions(character))
        {
            foreach (MissionKills kills in mission.Kills)
            {
                string fact = MissionGoals.KillsFact(id, kills);
                int have = character.Memory.Recall(fact);
                if (have >= kills.Count || !MissionGoals.Counts(kills, victim.Key, victim.Spec.Resident.Profession, victim.Faction))
                {
                    continue;
                }

                character.Memory.Remember(fact, have + 1, DateTimeOffset.UtcNow);
                ShowProgress(player, id, mission, kills.Name, have + 1, kills.Count);
                isCounted = true;
            }
        }

        if (isCounted)
        {
            MissionsChanged(player, character);
        }
    }

    /// <summary>The player made something at a station.</summary>
    private void Crafted(Player player, string recipe, int amount)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        bool isCounted = false;
        foreach ((string id, MissionDefinition mission) in ActiveMissions(character))
        {
            foreach (MissionCraft craft in mission.Crafts.Where(craft => craft.Recipe.Equals(recipe, StringComparison.OrdinalIgnoreCase)))
            {
                string fact = MissionGoals.CraftsFact(id, craft);
                int before = character.Memory.Recall(fact);
                if (before >= craft.Count)
                {
                    continue;
                }

                int have = Math.Min(before + amount, craft.Count);
                character.Memory.Remember(fact, have, DateTimeOffset.UtcNow);
                ShowProgress(player, id, mission, craft.Name, have, craft.Count);
                isCounted = true;
            }
        }

        if (isCounted)
        {
            MissionsChanged(player, character);
        }
    }

    /// <summary>A dialogue was held that may be a task of a mission in progress.</summary>
    private void DialogueHeld(Player player, string dialogue)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        bool isTask = false;
        foreach ((string id, MissionDefinition mission) in ActiveMissions(character))
        {
            if (mission.Tasks.TryGetValue(dialogue, out string? text))
            {
                isTask = true;
                ShowProgress(player, id, mission, text, 1, 1);
            }
        }

        if (isTask)
        {
            SendMissions(player);
        }
    }

    private void ShowProgress(Player player, string id, MissionDefinition mission, string goal, int have, int need) =>
        server.Network.Send(player, new MissionProgressMessage(mission.Title, goal, have, need, NameOf(Talks.ReceiverOf(id))));
}
