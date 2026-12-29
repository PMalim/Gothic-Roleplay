using GothicOnline.Commands;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Viewing and changing the memory about a player, to test dialogues.</summary>
public sealed partial class Gamemode
{
    [Command("memory", Permission = Accounts.AdminList.Permission, Description = "what NPCs remember about you; tests: /memory set <fact> [number], /memory remove <fact|*>")]
    private string Memory(Player caller, string action = "list", string fact = "", int value = 1)
    {
        if (!TryCharacter(caller, out PlayerCharacter? character))
        {
            return Tr("The server does not know your character yet.");
        }

        switch (action.ToLowerInvariant())
        {
            case "set" when fact.Length > 0:
                character.Memory.Remember(fact, value, DateTimeOffset.UtcNow);
                SendMissions(caller);
                return $"{fact} = {value}";

            case "remove" when fact.Length > 0:
                character.Memory.ForgetAll(fact == "*" ? "" : fact);
                SendMissions(caller);
                return Tr($"Forgotten: {fact}");

            default:
                string facts = string.Join(", ", character.Memory.Entries.OrderBy(entry => entry.Fact).Select(entry => $"{entry.Fact}={entry.Value}"));
                return facts.Length > 0 ? facts : Tr("Nobody remembers anything about you.");
        }
    }
}
