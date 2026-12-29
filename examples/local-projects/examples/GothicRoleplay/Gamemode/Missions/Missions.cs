using GothicOnline.Commands;
using GothicOnline.Network;
using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Missions from NPCs. Content: behaviors/missions.json; dialogues give and receive them.</summary>
public sealed partial class Gamemode
{
    private static readonly PacketLimits MissionLimits = new(maximumBytes: 128, messagesPerSecond: 4);

    private MissionBook Book => director.Content.Missions;

    private void StartMissions()
    {
        server.Network.Register<MissionsMessage>();
        server.Network.Register<MissionProgressMessage>();
        server.Network.On<MissionsRequestMessage>((player, _) => SendMissions(player), MissionLimits);
        server.Network.On<MissionAbandonMessage>((player, message) => AbandonMission(player, message.Mission), MissionLimits);
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Killer is Player killer && director.AgentOf(e.Victim) is { } victim)
            {
                Killed(killer, victim);
            }
        });
        StartFinds();
    }

    [Command("missions", Permission = Accounts.AdminList.Permission, Description = "your missions; /missions reset starts all missions and conversations anew (test)")]
    private string Missions(Player caller, string action = "list")
    {
        if (!TryCharacter(caller, out PlayerCharacter? character))
        {
            return Tr("The server does not know your character yet.");
        }

        if (action.Equals("reset", StringComparison.OrdinalIgnoreCase))
        {
            foreach (string mission in Book.Missions.Keys)
            {
                character.Memory.ForgetAll(MissionGoals.FactsOf(mission));
                character.Memory.ForgetAll(MissionGoals.FindsOf(mission));
                character.Memory.Forget(MissionBook.DoneFact(mission));
            }

            character.Memory.ForgetAll(DialogueMemory.Prefix);
            character.Missions.Clear();
            MissionsChanged(caller, character);
            return Tr("Missions and conversations start anew. Relations, rewards and remembered facts (/memory) stay.");
        }

        string Titles(IEnumerable<string> missions) =>
            string.Join(", ", missions.Select(id => Book.Find(id)?.Title ?? id)) is { Length: > 0 } text ? text : Tr("none");
        return Tr($"In progress: {Titles(character.Missions.Active)}. Finished: {Titles(character.Missions.Done)}. Journal: L.");
    }
}
