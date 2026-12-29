using GothicOnline.Network;
using GothicRoleplay.Dialogues;

namespace GothicRoleplay;

/// <summary>
/// Conversation with an NPC as in Gothic: left Ctrl opens it, the server gives lines and the client (dialogue/talk) shows
/// them. Here: its start, course and end.
/// </summary>
public sealed partial class Gamemode
{
    private const float DialogueRange = 650;

    private static readonly TimeSpan DialogueCheckPeriod = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan DialogueTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FarewellTime = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan BusyLineTime = TimeSpan.FromSeconds(3);
    private static readonly PacketLimits DialogueLimits = new(maximumBytes: 16, messagesPerSecond: 6);

    private readonly Dictionary<PlayerId, Conversation> conversations = [];
    private TimeSpan nextDialogueCheck;

    private sealed class Conversation(NpcAgent agent)
    {
        public NpcAgent Agent { get; } = agent;
        public IReadOnlyList<DialogueOption> Options { get; set; } = [];
        /// <summary>The dialogue just held, when answers to it should appear; empty: the main list.</summary>
        public string After { get; set; } = "";
        /// <summary>Id of the market a dialogue has opened; empty: the player cannot trade now.</summary>
        public string Market { get; set; } = "";
        public TimeSpan ActiveAt { get; set; }
    }

    /// <summary>A line the player can choose and what happens after it.</summary>
    private sealed record DialogueOption(string Text, Action Choose, bool IsLocked = false);

    private void StartDialogues()
    {
        server.Network.Register<DialogueMessage>();
        server.Network.Register<DialogueEndMessage>();
        server.Network.On<NpcTalkMessage>((player, _) => Approach(player), DialogueLimits);
        server.Network.On<DialogueChoiceMessage>((player, message) => Choose(player, message.Option), DialogueLimits);
        server.Events.PlayerDisconnected.Subscribe(e => EndDialogue(e.Player), priority: 100);
        server.Events.Tick.Subscribe(e => CheckDialogues(e.Elapsed));
    }

    private void Approach(Player player)
    {
        if (rides.TryGetValue(player.Id, out var current))
        {
            Dismount(current);
            return;
        }
        if (Selected(player) is not { IsAlive: true } agent || conversations.ContainsKey(player.Id) || !player.IsSpawned || player.IsDead || !director.IsPlaying(player))
        {
            return;
        }

        if (agent.Position.DistanceTo(player.Position).Centimeters > AgentDirector.TalkRange)
        {
            return;
        }

        if (OwnerOf(agent) is { Length: > 0 } farm)
        {
            Open(player, new LivestockWindow(this, player, agent, farm));
            return;
        }

        if (agent.IsAsleep)
        {
            return;
        }

        if (RideRules.Horse(agent.Spec.Instance.Value))
        {
            Mount(player, agent);
            return;
        }

        if (conversations.Values.Any(other => other.Agent == agent))
        {
            director.Say(agent, Tr("Wait, I am talking to somebody."), BusyLineTime);
            return;
        }

        NpcIdentity identity = director.IdentityOf(agent);
        if (identity.Community.Length == 0 || !CanTalk(player, agent))
        {
            // The behaviour tree refuses in its own words.
            director.Talk(agent, player);
            return;
        }

        var conversation = new Conversation(agent);
        conversations[player.Id] = conversation;
        director.StartDialogue(agent, player);
        Greet(player, conversation);
    }

    private bool CanTalk(Player player, NpcAgent agent) =>
        director.AttitudeOf(agent, player.Name) < Attitude.Hostile && !agent.Board.Has("enemy");

    private void Choose(Player player, byte option)
    {
        if (!conversations.TryGetValue(player.Id, out Conversation? conversation))
        {
            // For example after a reload of the gamemode.
            server.Network.Send(player, new DialogueEndMessage(-1));
            return;
        }

        conversation.ActiveAt = server.Clock.Elapsed;
        if (option >= conversation.Options.Count)
        {
            Leave(player, conversation);
            return;
        }

        conversation.Options[option].Choose();
    }

    private void CheckDialogues(TimeSpan now)
    {
        if (now < nextDialogueCheck || conversations.Count == 0)
        {
            return;
        }

        nextDialogueCheck = now + DialogueCheckPeriod;
        foreach ((PlayerId id, Conversation conversation) in conversations.ToArray())
        {
            Player? player = server.Players.FirstOrDefault(player => player.Id == id);
            if (player is null)
            {
                Forget(id);
            }
            else if (!CanContinue(player, conversation, now))
            {
                EndDialogue(player);
            }
        }
    }

    private bool CanContinue(Player player, Conversation conversation, TimeSpan now) =>
        player is { IsSpawned: true, IsDead: false }
        && conversation.Agent.IsAlive
        && now - conversation.ActiveAt < DialogueTimeout
        && conversation.Agent.Position.DistanceTo(player.Position).Centimeters <= DialogueRange
        && CanTalk(player, conversation.Agent);

    private void EndDialogue(Player player)
    {
        if (Forget(player.Id) is { } conversation && player.IsValid)
        {
            server.Network.Send(player, new DialogueEndMessage(conversation.Agent.Npc?.Id.Value ?? -1));
        }
    }

    private Conversation? Forget(PlayerId id)
    {
        if (!conversations.Remove(id, out Conversation? conversation))
        {
            return null;
        }

        director.StopDialogue(conversation.Agent);
        return conversation;
    }
}
