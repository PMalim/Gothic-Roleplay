namespace GothicRoleplay.Agents;

/// <summary>Server events NPCs react to.</summary>
public sealed partial class AgentDirector
{
    public void Start()
    {
        now = server.Clock.Elapsed; // after a hot reload the session clock is already running
        subscriptions.Add(server.Events.Tick.Subscribe(e => Update(e.Elapsed)));
        // The host reports a finished action; the agent decides in the next tick. Not inside this event: G2O is still
        // processing that NPC's action queue, and touching it from here crashes the server.
        subscriptions.Add(server.Events.NpcActionCompleted.Subscribe(e =>
        {
            if (!disposed && byNpc.TryGetValue(e.Npc, out NpcAgent? agent)) agent.ActionFinished(e.Action.Value, e.Success);
        }));
        subscriptions.Add(server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (disposed || e.Attacker is null) return;
            if (e.Attacker is Npc striker && byNpc.TryGetValue(striker, out NpcAgent? winner)) winner.Pursuit.Hit(e.Victim);
            if (e.Victim is not Npc victim || !byNpc.TryGetValue(victim, out NpcAgent? agent)) return;
            // Several NPCs around one player hit each other: that is neither damage nor a reason to fight.
            if (e.Attacker is Npc other && byNpc.TryGetValue(other, out NpcAgent? ally) && RelationOf(agent, ally.Faction) == Relation.Friend) { e.Cancel(); return; }
            if (e.Attacker is Player player)
            {
                Offend(agent, player, Content.Settings.GrudgeHours);
                RelationsOf(SafeName(player))?.Hit(IdentityOf(agent), Content.Settings);
            }
            agent.Attackers[e.Attacker] = now;
            agent.Pursuit.Hit(e.Attacker);
            agent.PreviewUntil = TimeSpan.Zero;
            agent.Wake = true;
        }));
        subscriptions.Add(server.Events.CharacterDied.Subscribe(e =>
        {
            if (disposed || e.Victim is not Npc victim || !byNpc.TryGetValue(victim, out NpcAgent? agent)) return;
            NpcAgent? killer = e.Killer is Npc k ? byNpc.GetValueOrDefault(k) : null;
            if (e.Killer is Player murderer)
            {
                Offend(agent, murderer, Content.Settings.MurderHours);
                RelationsOf(SafeName(murderer))?.Kill(IdentityOf(agent), Content.Settings);
                SwearVendetta(agent, murderer);
            }
            server.Post(_ => Kill(agent, killer, e.Killer));
        }));
        subscriptions.Add(server.Events.CharacterDied.Subscribe(e =>
        {
            // A beaten player: the fight is over, the grudge stays.
            if (disposed || e.Victim is not Player beaten) return;
            Social.StopFighting(SafeName(beaten), now);
            ground.Forget(SafeName(beaten));
            foreach (NpcAgent agent in agents) agent.Attackers.Remove(beaten);
        }));
        subscriptions.Add(server.Events.PlayerDisconnected.Subscribe(e => Forget(e.Player)));
        if (Content.Settings.StartTime is { } start)
        {
            int minutes = Schedule.ParseMinutes(start);
            server.SetTime(new GameTime(minutes / 60 % 24, minutes % 60));
        }
    }

    /// <summary>The player left the server or the world.</summary>
    public void Forget(Player player)
    {
        strikes.Forget(player);
        observers.Remove(player.Id);
        Watchers.Remove(player.Id);
        Ghosts.Remove(player.Id);
        Editing.Remove(player.Id);
        foreach (NpcAgent agent in agents)
        {
            agent.Attackers.Remove(player);
        }
    }
}
