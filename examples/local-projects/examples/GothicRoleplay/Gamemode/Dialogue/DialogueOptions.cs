using GothicOnline.Api;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Missions;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

/// <summary>
/// Lines: what the player can say and what the NPC answers. The server checks the requirements, and again on the choice.
/// </summary>
public sealed partial class Gamemode
{
    private static string EndText => Tr("END");

    private DialogueBook Talks => director.Content.Dialogues;

    /// <summary>The greeting and the first list of topics.</summary>
    private void Greet(Player player, Conversation conversation)
    {
        if (StoryOf(player, conversation.Agent) is not { } story)
        {
            Reply(player, conversation, "", "", [EndOption(player, conversation)]);
            return;
        }

        if (Talks.Pick(DialogueKind.Greeting, SpeakerOf(conversation.Agent), story) is { } greeting)
        {
            Say(player, conversation, greeting);
        }
        else
        {
            Reply(player, conversation, "", "");
        }
    }

    /// <summary>The player chose these words: the first dialogue that has them and matches now is held.</summary>
    private void Ask(Player player, Conversation conversation, string words)
    {
        SpokenLine? line = LinesFor(player, conversation)
            .FirstOrDefault(line => line.State == LineState.Open && line.Dialogue.Player.Equals(words, StringComparison.OrdinalIgnoreCase));
        if (line is null)
        {
            // Things have changed since the options were shown.
            Reply(player, conversation, "", "");
            return;
        }

        Say(player, conversation, line);
    }

    /// <summary>Holds a dialogue: remembers it, runs its actions and shows the answer with the next lines.</summary>
    private void Say(Player player, Conversation conversation, SpokenLine line)
    {
        NpcAgent agent = conversation.Agent;
        if (StoryOf(player, agent) is not { } story)
        {
            return;
        }

        DialogueDefinition dialogue = line.Dialogue;
        // Chosen before the actions: afterwards the mission it speaks about may be over.
        string answer = TextFor(player, agent, dialogue.Text.Pick(agent.Random));
        line.Record(agent.Key, story);
        Run(player, story, line.Id, dialogue.Do);
        DialogueHeld(player, line.Id);
        if (dialogue.Do.TakesOver)
        {
            if (answer.Length > 0)
            {
                director.Say(agent, answer, ShoutTime);
            }

            return;
        }

        if (!conversations.ContainsKey(player.Id))
        {
            return;
        }

        if (!dialogue.Do.Ends)
        {
            conversation.After = line.Id;
            Reply(player, conversation, dialogue.Player, answer);
        }
        else if (answer.Length > 0)
        {
            Reply(player, conversation, dialogue.Player, answer, [new DialogueOption(EndText, () => EndDialogue(player))]);
        }
        else
        {
            Leave(player, conversation);
        }
    }

    /// <summary>Sends a line of the NPC and what the player can say now (without options: the matching dialogues).</summary>
    private void Reply(Player player, Conversation conversation, string question, string answer, IReadOnlyList<DialogueOption>? options = null)
    {
        NpcAgent agent = conversation.Agent;
        conversation.Options = options ?? OptionsFor(player, conversation);
        conversation.ActiveAt = server.Clock.Elapsed;
        server.Network.Send(player, new DialogueMessage(
            agent.Npc!.Id.Value,
            agent.Name,
            TextFor(player, agent, question),
            answer,
            [.. conversation.Options.Select(option => option.Text)],
            [.. conversation.Options.Select(option => option.IsLocked)]));
    }

    private IReadOnlyList<DialogueOption> OptionsFor(Player player, Conversation conversation)
    {
        IReadOnlyList<SpokenLine> lines = LinesFor(player, conversation);
        if (conversation.After.Length > 0)
        {
            if (lines.Any(line => line.State == LineState.Open))
            {
                return [.. lines.Select(line => OptionOf(player, conversation, line))];
            }

            conversation.After = "";
            lines = LinesFor(player, conversation);
        }

        return [.. lines.Select(line => OptionOf(player, conversation, line)), EndOption(player, conversation)];
    }

    private IReadOnlyList<SpokenLine> LinesFor(Player player, Conversation conversation) =>
        StoryOf(player, conversation.Agent) is { } story ? Talks.Choices(SpeakerOf(conversation.Agent), story, conversation.After) : [];

    private DialogueOption OptionOf(Player player, Conversation conversation, SpokenLine line)
    {
        string text = TextFor(player, conversation.Agent, line.Dialogue.Player);
        if (line.State == LineState.Open)
        {
            return new DialogueOption(text, () => Ask(player, conversation, line.Dialogue.Player));
        }

        IEnumerable<string> missing = StoryOf(player, conversation.Agent) is { } story
            ? line.Dialogue.Do.MissingFor(story).Select(cost => $"{TitleOf(cost.Key)} x{cost.Value}")
            : [];
        return new DialogueOption($"{text} (brakuje: {string.Join(", ", missing)})", () => Reply(player, conversation, "", ""), IsLocked: true);
    }

    private DialogueOption EndOption(Player player, Conversation conversation) => new(EndText, () => Leave(player, conversation));

    /// <summary>The player ends the conversation and the NPC says goodbye above its head.</summary>
    private void Leave(Player player, Conversation conversation)
    {
        NpcAgent agent = conversation.Agent;
        if (StoryOf(player, agent) is { } story && Talks.Pick(DialogueKind.Farewell, SpeakerOf(agent), story) is { } farewell)
        {
            director.Say(agent, TextFor(player, agent, farewell.Dialogue.Text.Pick(agent.Random)), FarewellTime);
            farewell.Record(agent.Key, story);
            Run(player, story, farewell.Id, farewell.Dialogue.Do);
        }

        EndDialogue(player);
    }

    private string TextFor(Player player, NpcAgent agent, string text) =>
        DialogueText.Fill(text, SpeakerOf(agent), player.Name, mission => LeftOf(player, mission));

    /// <summary>What the mission still needs, e.g. "Turnip x5".</summary>
    private string LeftOf(Player player, string id)
    {
        if (Book.Find(id) is not { } mission || !TryCharacter(player, out Players.PlayerCharacter? character))
        {
            return "";
        }

        IEnumerable<string> left = MissionGoals.Of(id, mission, new GoalView(this, player, character), TitleOf)
            .Where(goal => !goal.IsDone)
            .Select(goal => goal.Need > 1 || goal.Item.Length > 0 ? $"{goal.Name} x{goal.Need - goal.Have}" : goal.Name);
        return string.Join(", ", left) is { Length: > 0 } text ? text : Tr("nothing");
    }

    private DialogueSpeaker SpeakerOf(NpcAgent agent)
    {
        string community = director.IdentityOf(agent).Community;
        return new DialogueSpeaker
        {
            Key = agent.Key,
            Profession = agent.Spec.Resident.Profession,
            Faction = agent.Faction,
            Community = community,
            Name = agent.Name,
            Label = agent.Spec.Label,
            Place = director.Content.Settings.Communities.GetValueOrDefault(community)?.Label ?? "",
            Leader = LeaderOf(community)?.Name ?? "",
        };
    }

    /// <summary>The character who takes the fines of the community. Null: nobody is named.</summary>
    private NpcAgent? LeaderOf(string community) =>
        director.Content.Settings.Communities.GetValueOrDefault(community)?.Leader is { Length: > 0 } leader
            ? director.Agents.FirstOrDefault(agent => NpcKey.Matches(agent.Key, leader))
            : null;
}
