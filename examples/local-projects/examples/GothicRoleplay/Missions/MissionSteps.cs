using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Players;

namespace GothicRoleplay.Missions;

/// <summary>What starting and finishing a mission changes in the character. Items and rewards are up to the caller.</summary>
public static class MissionSteps
{
    public static bool Start(PlayerCharacter character, string id, MissionDefinition mission, bool again)
    {
        if (!character.Missions.Accept(id, again))
        {
            return false;
        }

        character.Memory.ForgetAll(MissionGoals.FactsOf(id));
        foreach (string task in mission.Tasks.Keys)
        {
            // A talk held before the mission does not count for it.
            DialogueMemory.Forget(character.Memory, task);
        }

        return true;
    }

    public static void Finish(PlayerCharacter character, string id)
    {
        character.Missions.Complete(id);
        string doneFact = MissionBook.DoneFact(id);
        character.Memory.Remember(doneFact, character.Memory.Recall(doneFact) + 1, DateTimeOffset.UtcNow);
        character.Memory.ForgetAll(MissionGoals.FactsOf(id));
        character.Memory.ForgetAll(MissionGoals.FindsOf(id));
    }
}
