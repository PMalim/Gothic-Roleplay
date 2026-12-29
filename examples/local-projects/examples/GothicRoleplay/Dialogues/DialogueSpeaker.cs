using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues;

/// <summary>The character the player talks to and the names put into lines.</summary>
public sealed record DialogueSpeaker
{
    public required string Key { get; init; }
    public required string Profession { get; init; }
    public required string Faction { get; init; }
    public required string Community { get; init; }
    public string Name { get; init; } = "";
    public string Label { get; init; } = "";

    /// <summary>Name of the community, e.g. "Akil's farm".</summary>
    public string Place { get; init; } = "";

    /// <summary>Name of the leader of the community.</summary>
    public string Leader { get; init; } = "";

    public DialogueFit FitOf(DialogueDefinition dialogue)
    {
        if (dialogue.Who.Count == 0)
        {
            return DialogueFit.Group;
        }

        if (dialogue.Who.Exists(IsIn))
        {
            return DialogueFit.Group;
        }

        return dialogue.Who.Exists(who => NpcKey.Matches(Key, who)) ? DialogueFit.Person : DialogueFit.None;
    }

    private bool IsIn(string group) =>
        group.Equals(Profession, StringComparison.OrdinalIgnoreCase)
        || group.Equals(Faction, StringComparison.OrdinalIgnoreCase)
        || group.Equals(Community, StringComparison.OrdinalIgnoreCase);
}

/// <summary>A dialogue written for one character wins over one of its group.</summary>
public enum DialogueFit
{
    Person,
    Group,
    None,
}
