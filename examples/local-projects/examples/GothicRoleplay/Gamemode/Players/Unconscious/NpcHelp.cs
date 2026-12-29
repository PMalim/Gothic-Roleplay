using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>A friendly character has knelt by an unconscious player (the block NPC_AI_RESCUE): the player gets up.</summary>
public sealed partial class Gamemode
{
    private void StartNpcHelp()
    {
        director.IsUnconscious = player => player.IsDead && TryCharacter(player, out PlayerCharacter? character) && character.IsUnconscious;
        director.BroughtRound += BringRound;
    }

    private void BringRound(NpcAgent agent, Player patient)
    {
        if (!patient.IsValid || !director.IsUnconscious(patient))
        {
            return;
        }

        double part = director.Content.Settings.Rescue.HealthPercent / 100;
        Raise(patient, FirstAid.HealthAfter(part, patient.MaxHealth));
        Notify(patient, Tr($"{agent.Name} healed you. You can get up."));
        server.Log($"First aid: {agent.Name} brings {patient.Name} round.");
    }
}
