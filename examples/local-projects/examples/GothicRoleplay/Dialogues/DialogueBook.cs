using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues;

/// <summary>behaviors/dialogues.json: a flat list of all dialogues. The key is the id of the dialogue.</summary>
public sealed class DialogueBook
{
    public const string FileName = "dialogues.json";

    public Dictionary<string, DialogueDefinition> Dialogues { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public DialogueDefinition? Find(string id) => Dialogues.GetValueOrDefault(id);

    public IEnumerable<StoryActions> AllActions => Dialogues.Values.Select(dialogue => dialogue.Do);

    /// <summary>A greeting or a farewell: the first that matches. An empty text: the character says nothing.</summary>
    public SpokenLine? Pick(DialogueKind kind, DialogueSpeaker speaker, IStoryView story) =>
        For(speaker, dialogue => dialogue.Kind == kind)
            .Select(line => line.In(speaker, story))
            .FirstOrDefault(line => line.State == LineState.Open);

    /// <summary>
    /// Lines to choose from. When several dialogues have the same words of the player, the first one whose requirements are
    /// met counts.
    /// </summary>
    /// <param name="after">Id of the dialogue they appear after; empty: the main list.</param>
    public IReadOnlyList<SpokenLine> Choices(DialogueSpeaker speaker, IStoryView story, string after = "") =>
    [
        .. For(speaker, dialogue => dialogue.Kind == DialogueKind.Question && IsAfter(dialogue, after))
            .GroupBy(line => line.Dialogue.Player, StringComparer.OrdinalIgnoreCase)
            .Select(variants => variants.Select(line => line.In(speaker, story)).FirstOrDefault(line => line.State != LineState.Unfit))
            .OfType<SpokenLine>()
            .Where(line => line.State is LineState.Open or LineState.TooPoor),
    ];

    /// <summary>Whose the dialogue is. An answer without "who" belongs to whoever said what it appears after.</summary>
    public IReadOnlyList<string> OwnersOf(string id) => OwnersOf(id, []);

    /// <summary>The character that gives or receives the mission; empty: nobody in particular.</summary>
    public string GiverOf(string mission) => PersonWith(actions => actions.Starts(mission));

    public string ReceiverOf(string mission) => PersonWith(actions => actions.Finishes(mission));

    private string PersonWith(Func<StoryActions, bool> isWanted) =>
        Dialogues.Where(entry => isWanted(entry.Value.Do)).SelectMany(entry => OwnersOf(entry.Key)).FirstOrDefault() ?? "";

    private IReadOnlyList<string> OwnersOf(string id, HashSet<string> visited)
    {
        if (!visited.Add(id) || Find(id) is not { } dialogue)
        {
            return [];
        }

        return dialogue.Who.Count > 0
            ? dialogue.Who
            : [.. dialogue.After.SelectMany(parent => OwnersOf(parent, visited)).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static bool IsAfter(DialogueDefinition dialogue, string after) => after.Length == 0
        ? dialogue.After.Count == 0
        : dialogue.After.Contains(after, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Dialogues written for this character first, then the shared ones; both by "order" and by their place in the file.
    /// </summary>
    private IEnumerable<SpokenLine> For(DialogueSpeaker speaker, Func<DialogueDefinition, bool> isWanted) => Dialogues
        .Where(entry => isWanted(entry.Value) && speaker.FitOf(entry.Value) != DialogueFit.None)
        .OrderBy(entry => speaker.FitOf(entry.Value))
        .ThenBy(entry => entry.Value.Order)
        .Select(entry => new SpokenLine(entry.Key, entry.Value));
}
