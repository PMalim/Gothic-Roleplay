using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues;

public enum DialogueKind
{
    /// <summary>A line the player picks from the list.</summary>
    Question,

    /// <summary>The character speaks first.</summary>
    Greeting,

    /// <summary>The last words of the character after the conversation ends.</summary>
    Farewell,
}

/// <summary>
/// One dialogue from behaviors/dialogues.json: the player says something, the character answers. "when" tells when it is
/// available and "do" what happens after it.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class DialogueDefinition
{
    /// <summary>
    /// Whose dialogue it is: keys of characters or groups (profession, faction, community). Empty: everybody's.
    /// </summary>
    public List<string> Who { get; init; } = [];

    public DialogueKind Kind { get; init; }

    /// <summary>Ids of the dialogues right after which it appears. Empty: it is on the main list.</summary>
    public List<string> After { get; init; } = [];

    /// <summary>Words of the player.</summary>
    public string Player { get; init; } = "";

    /// <summary>The answer of the character. A random one from the list.</summary>
    public DialogueLines Text { get; init; } = DialogueLines.None;

    public Requirement When { get; init; } = Requirement.None;
    public StoryActions Do { get; init; } = StoryActions.None;

    /// <summary>Every player can say it to the same character only once.</summary>
    public bool Once { get; init; }

    /// <summary>Instead of "once": how many times and how often.</summary>
    public RepeatRule? Repeat { get; init; }

    /// <summary>Place on the list: a smaller number stands higher.</summary>
    public int Order { get; init; }

    [JsonIgnore]
    public RepeatRule? Limit => Once ? RepeatRule.Once : Repeat;
}
