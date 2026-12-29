using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Items;

namespace GothicRoleplay.Rules;

/// <summary>Names requirements and actions can refer to. An empty set: not known yet, so nothing is checked.</summary>
public sealed class RuleCatalog
{
    public IReadOnlyCollection<string> Items { get; init; } = [];
    public IReadOnlyCollection<string> Missions { get; init; } = [];
    public IReadOnlyCollection<string> Communities { get; init; } = [];
    public IReadOnlyCollection<string> Guilds { get; init; } = [];
    public IReadOnlyCollection<string> Npcs { get; init; } = [];
    /// <summary>Ids of markets.</summary>
    public IReadOnlyCollection<string> Markets { get; init; } = [];
    /// <summary>Ids of rooms to rent (life.json).</summary>
    public IReadOnlyCollection<string> Rooms { get; init; } = [];
    /// <summary>Ids of rounds of guards (life.json).</summary>
    public IReadOnlyCollection<string> Patrols { get; init; } = [];
    /// <summary>Ids of areas (areas.json).</summary>
    public IReadOnlyCollection<string> Areas { get; init; } = [];
    /// <summary>Ids of visits of beasts (areas.json, "beasts" of an area).</summary>
    public IReadOnlyCollection<string> Visits { get; init; } = [];
    /// <summary>Ids of dialogues.</summary>
    public IReadOnlyCollection<string> Dialogues { get; init; } = [];
    public ItemBook Book { get; init; } = new();

    public static void Demand(IEnumerable<string> names, IReadOnlyCollection<string> known, string what)
    {
        if (known.Count == 0)
        {
            return;
        }

        foreach (string name in names)
        {
            if (!known.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(Tr($"there is no {what} '{name}'{Hint(name, known)}"));
            }
        }
    }

    public void DemandNpc(string npc)
    {
        if (npc.Length > 0 && Npcs.Count > 0 && !Npcs.Any(key => NpcKey.Matches(key, npc)))
        {
            throw new InvalidDataException(Tr($"there is no character '{npc}'{Hint(npc, Npcs)}"));
        }
    }

    /// <param name="dialogues">"id" or "character/id".</param>
    public void DemandDialogues(IEnumerable<string> dialogues)
    {
        foreach ((string npc, string id) in dialogues.Select(DialogueMemory.Split))
        {
            Demand([id], Dialogues, Tr("dialogue"));
            DemandNpc(npc);
        }
    }

    internal static string Hint(string name, IEnumerable<string> known)
    {
        string? similar = known
            .Select(candidate => (candidate, Distance: TreeBuilder.Distance(name.ToLowerInvariant(), candidate.ToLowerInvariant())))
            .Where(item => item.Distance <= Math.Max(2, name.Length / 3))
            .OrderBy(item => item.Distance)
            .Select(item => item.candidate)
            .FirstOrDefault();
        return similar is null ? "" : Tr($" (maybe '{similar}'?)");
    }
}
