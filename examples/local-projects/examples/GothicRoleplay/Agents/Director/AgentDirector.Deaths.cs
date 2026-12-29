namespace GothicRoleplay.Agents;

/// <summary>Death, respawn and permanent death.</summary>
public sealed partial class AgentDirector
{
    /// <summary>Death of an agent (a G2O event or a fight simulated off screen).</summary>
    public void Kill(NpcAgent agent, NpcAgent? killer, Character? killerCharacter)
    {
        if (agent.State != AgentState.Alive) return;
        agent.State = AgentState.Dead;
        agent.DiedAt = now;
        try { agent.Tree?.Abort(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
        agent.ResetActions();
        if (agent.Npc is { } body) strikes.Forget(body);
        Content.Places.Release(agent);
        foreach (string key in new[] { "enemy", "danger", "threat", "prey", "friend", "player", "attacker", "kill", "talk", "herder", DialogueKey }) agent.Board.Remove(key);
        if (killer is { IsAlive: true })
        {
            killer.Board.Set("kill", agent.Position);
            killer.Board.Set("kill.at", now);
            killer.Wake = true;
        }
        string by = killer?.Name ?? (killerCharacter is Player p ? SafeName(p) : "?");
        Log($"{agent.Name} ({agent.Spec.Label}) died: {by}.");
    }

    /// <summary>Dies without a blow: the body is taken away, because G2O leaves somebody with no health standing.</summary>
    public void Remove(NpcAgent agent, Player? killer)
    {
        Kill(agent, null, killer);
        DestroyNpc(agent);
    }

    /// <summary>Somebody killed for good only disappears from the ground; the rest return.</summary>
    private void RaiseOrBury(NpcAgent agent)
    {
        if (agent.StaysDead)
        {
            return;
        }

        if (!fallen.Contains(agent.Key))
        {
            Respawn(agent);
        }
        else if (agent.Npc is not null)
        {
            DestroyNpc(agent);
        }
    }

    /// <summary>Deaths from the database: these characters disappear from the world.</summary>
    public void Bury(IEnumerable<string> keys)
    {
        fallen.UnionWith(keys);
        foreach (NpcAgent agent in agents.Where(agent => agent.State == AgentState.Alive && fallen.Contains(agent.Key)))
        {
            Kill(agent, null, null);
            DestroyNpc(agent);
        }
    }

    /// <summary>Takes a permanent death back. The characters return in the next step.</summary>
    public IReadOnlyList<string> Revive(Func<NpcAgent, bool> chosen)
    {
        NpcAgent[] back = [.. agents.Where(agent => fallen.Contains(agent.Key) && chosen(agent))];
        foreach (NpcAgent agent in back)
        {
            fallen.Remove(agent.Key);
            agent.DiedAt = TimeSpan.MinValue / 2;
        }

        return [.. back.Select(agent => agent.Key)];
    }
}
