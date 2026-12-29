using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues.Memory;

/// <summary>Which dialogues the player has held and with whom. Kept in their memory as counters "said:character/id".</summary>
public static class DialogueMemory
{
    public const string Prefix = "said:";

    public static string FactOf(string npc, string id) => $"{Prefix}{npc}/{id}";

    /// <param name="dialogue">"id", or "character/id" when only a talk with that character counts.</param>
    /// <param name="speaker">For a bare "id": only with this one; empty: with anybody.</param>
    public static int TimesSaid(PlayerMemory memory, string dialogue, string speaker = "") =>
        Entries(memory, dialogue, speaker).Sum(entry => entry.Value);

    public static void Forget(PlayerMemory memory, string dialogue, string speaker = "")
    {
        foreach (MemoryEntry entry in Entries(memory, dialogue, speaker).ToArray())
        {
            memory.Forget(entry.Fact);
        }
    }

    /// <summary>"npc:bau_5001_mirka/DIA_MIRKA_HELP" → "npc:bau_5001_mirka" and "DIA_MIRKA_HELP".</summary>
    public static (string Npc, string Id) Split(string dialogue)
    {
        int slash = dialogue.IndexOf('/');
        return slash < 0 ? ("", dialogue) : (dialogue[..slash], dialogue[(slash + 1)..]);
    }

    private static IEnumerable<MemoryEntry> Entries(PlayerMemory memory, string dialogue, string speaker)
    {
        (string npc, string id) = Split(dialogue);
        return memory.Entries.Where(entry =>
        {
            if (!entry.Fact.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            (string knownNpc, string knownId) = Split(entry.Fact[Prefix.Length..]);
            bool isWho = npc.Length > 0
                ? NpcKey.Matches(knownNpc, npc)
                : speaker.Length == 0 || knownNpc.Equals(speaker, StringComparison.OrdinalIgnoreCase);
            return isWho && knownId.Equals(id, StringComparison.OrdinalIgnoreCase);
        });
    }
}
