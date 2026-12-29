using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues;

/// <summary>
/// Checks dialogues before they are loaded. An error rejects the change, a warning goes to the log and the panel.
/// </summary>
public static class DialogueCheck
{
    /// <param name="groups">Professions, factions and communities that may stand in "who".</param>
    public static void Demand(DialogueBook book, RuleCatalog catalog, IReadOnlyCollection<string> groups)
    {
        foreach ((string id, DialogueDefinition dialogue) in book.Dialogues)
        {
            try
            {
                Demand(id.Length > 0 && id.All(sign => char.IsLetterOrDigit(sign) || sign is '-' or '_'), Tr("the id can only have letters, digits, '-' and '_'"));
                DemandWords(dialogue);
                DemandLinks(book, id, dialogue, catalog, groups);
                Demand(!dialogue.Once || dialogue.Repeat is null, Tr("'once' and 'repeat' at the same time"));
                dialogue.Repeat?.Check();
                dialogue.When.Check(catalog);
                dialogue.Do.Check(catalog);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(Tr($"dialogue '{id}': {error.Message}."), error);
            }
        }
    }

    /// <summary>Dialogues that will never appear.</summary>
    public static IEnumerable<string> Warnings(DialogueBook book) => book.Dialogues
        .Where(entry => !IsReachable(book, entry.Key, []))
        .Select(entry => Tr($"Dialogue '{entry.Key}' will never appear: it waits for dialogues that wait for it."));

    private static void DemandWords(DialogueDefinition dialogue)
    {
        if (dialogue.Kind == DialogueKind.Question)
        {
            Demand(dialogue.Player.Length > 0, Tr("what the player says ('player') is missing"));
            Demand(!dialogue.Text.IsEmpty || !dialogue.Do.IsEmpty, Tr("nothing happens after it: add an answer ('text') or an action ('do')"));
            return;
        }

        Demand(dialogue.Player.Length == 0, Tr("only the character speaks in a greeting and a farewell, so no 'player'"));
        Demand(!dialogue.Text.IsEmpty, Tr("what the character says ('text') is missing"));
        Demand(dialogue.After.Count == 0, Tr("a greeting and a farewell do not appear after another dialogue ('after')"));
        Demand(!dialogue.Do.TakesOver, Tr("the actions market, attack and teleport only work after the player's words"));
    }

    private static void DemandLinks(DialogueBook book, string id, DialogueDefinition dialogue, RuleCatalog catalog, IReadOnlyCollection<string> groups)
    {
        foreach (string who in dialogue.Who.Where(who => !groups.Contains(who, StringComparer.OrdinalIgnoreCase)))
        {
            Demand(who.Length > 0, Tr("an empty place in 'who'"));
            catalog.DemandNpc(who);
        }

        foreach (string parent in dialogue.After)
        {
            Demand(book.Find(parent) is not null, Tr($"there is no dialogue '{parent}' from 'after'{RuleCatalog.Hint(parent, book.Dialogues.Keys)}"));
            Demand(book.Find(parent)!.Kind != DialogueKind.Farewell, Tr("the conversation ends after a farewell, so nothing will appear after it"));
            Demand(!parent.Equals(id, StringComparison.OrdinalIgnoreCase), Tr("cannot appear after itself"));
        }

        foreach (string mission in dialogue.Text.All.SelectMany(DialogueText.MissionsIn))
        {
            RuleCatalog.Demand([mission], catalog.Missions, Tr("mission from {left:...}"));
        }
    }

    private static bool IsReachable(DialogueBook book, string id, HashSet<string> visited) =>
        visited.Add(id)
        && book.Find(id) is { } dialogue
        && (dialogue.After.Count == 0 || dialogue.After.Exists(parent => IsReachable(book, parent, visited)));

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
