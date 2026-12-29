using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Dialogues;

public enum LineState
{
    /// <summary>The requirements are not met. Another dialogue with the same words may match instead.</summary>
    Unfit,

    /// <summary>Matches, but it has been said and cannot be repeated yet.</summary>
    Spent,

    /// <summary>Matches, but the player has nothing to pay with.</summary>
    TooPoor,

    Open,
}

/// <summary>A dialogue in a talk with one character and whether it can be chosen now.</summary>
public sealed record SpokenLine(string Id, DialogueDefinition Dialogue, LineState State = LineState.Unfit)
{
    public SpokenLine In(DialogueSpeaker speaker, IStoryView story) => this with { State = StateFor(speaker.Key, story) };

    /// <summary>Remembers that it was said: for single dialogues and the requirements of others.</summary>
    public void Record(string npc, IStory story)
    {
        string fact = DialogueMemory.FactOf(npc, Id);
        story.Remember(fact, story.Recall(fact) + 1);
    }

    private LineState StateFor(string npc, IStoryView story)
    {
        if (!Dialogue.When.IsMet(story) || !Dialogue.Do.IsPossible(story))
        {
            return LineState.Unfit;
        }

        string fact = DialogueMemory.FactOf(npc, Id);
        if (Dialogue.Limit is { } limit && !limit.Allows(story.Recall(fact), story.TimeSince(fact)))
        {
            return LineState.Spent;
        }

        return Dialogue.Do.MissingFor(story).Count == 0 ? LineState.Open : LineState.TooPoor;
    }
}
