namespace GothicRoleplay.Agents;

/// <summary>Conversation and lines above the head.</summary>
public sealed partial class AgentDirector
{
    /// <summary>
    /// A player addresses an NPC (left Ctrl): the tree gets the key "talk" and decides whether and what to answer.
    /// </summary>
    public void Talk(NpcAgent agent, Player player)
    {
        if (!agent.IsAlive || Hidden(player) || agent.Position.DistanceTo(player.Position).Centimeters > TalkRange) return;
        agent.Board.Set("talk", player);
        agent.Board.Set("talk.at", now);
        agent.Wake = true;
        greetings.Met(agent.Key, SafeName(player), now);
    }

    /// <summary>The NPC faces the player and stays until the conversation ends (Gamemode/Dialogue).</summary>
    public void StartDialogue(NpcAgent agent, Player player)
    {
        agent.Board.Set(DialogueKey, player);
        agent.Wake = true;
        greetings.Met(agent.Key, SafeName(player), now);
        RelationsOf(SafeName(player))?.Talk(IdentityOf(agent), Content.Settings, DateTimeOffset.UtcNow);
    }

    public void StopDialogue(NpcAgent agent)
    {
        agent.Board.Remove(DialogueKey);
        agent.Wake = true;
    }

    /// <summary>A line above the head of an NPC, for players nearby (client: npc/overlay) and in the /bt preview.</summary>
    public void Say(NpcAgent agent, string text, TimeSpan duration)
    {
        if (agent.Npc is not { IsValid: true } npc) return;
        agent.Said = text;
        agent.SaidAt = now;
        float radius = (float)Content.Settings.SpeechRadius;
        var message = new NpcSayMessage(npc.Id.Value, Ascii(text), (int)duration.TotalMilliseconds);
        foreach (Observer observer in observers.Values)
            if (observer.Position.DistanceTo(agent.Position).Centimeters <= radius) server.Network.Send(observer.Player, message);
    }
}
