namespace GothicRoleplay.Agents;

/// <summary>The main loop: a snapshot of the world, then thinking in turns.</summary>
public sealed partial class AgentDirector
{
    /// <summary>
    /// The most time NPCs may think in one server step. Who did not fit starts the next one; those who fight always think.
    /// </summary>
    private static readonly TimeSpan ThinkBudget = TimeSpan.FromMilliseconds(5);
    /// <summary>Every so many passes over the world also cover NPCs far from players.</summary>
    private const int FarScanEvery = 5;

    private void Update(TimeSpan elapsed)
    {
        if (disposed) return;
        now = elapsed;
        long begun = System.Diagnostics.Stopwatch.GetTimestamp();
        if (now >= nextScan) { nextScan = now + ScanPeriod; Scan(); GiveAnswers(); }
        if (now >= nextWorld) { nextWorld = now + TimeSpan.FromSeconds(1); UpdateWorld(); }
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        TimeSpan think = TimeSpan.FromSeconds(Math.Max(0.05, Content.Settings.ThinkSeconds));
        int? firstWaiting = null;
        for (int i = 0; i < agents.Count; i++)
        {
            int index = (firstToThink + i) % agents.Count;
            NpcAgent agent = agents[index];
            if (agent.State == AgentState.Dead)
            {
                if (now - agent.DiedAt >= TimeSpan.FromSeconds(Content.Settings.RespawnSeconds)) RaiseOrBury(agent);
                continue;
            }
            if (agent.Mounted || now < agent.PreviewUntil || (!agent.Wake && now < agent.NextThink)) continue;
            if (!agent.InCombat && System.Diagnostics.Stopwatch.GetElapsedTime(started) > ThinkBudget)
            {
                firstWaiting ??= index;
                continue;
            }

            agent.Wake = false;
            agent.NextThink = now + think * (0.8 + 0.4 * agent.Random.NextDouble()) * (agent.IsFar ? Math.Max(1, Content.Settings.FarSlowdown) : 1);
            Think(agent);
        }

        firstToThink = firstWaiting ?? 0;
        ThinkTime += System.Diagnostics.Stopwatch.GetElapsedTime(started);
        if (now >= nextDebug) { nextDebug = now + TimeSpan.FromMilliseconds(400); PublishDebug(); }
        if (now >= nextReport) { nextReport = now + ReportPeriod; Report(); }
        TimeSpan spent = System.Diagnostics.Stopwatch.GetElapsedTime(begun);
        busy += spent;
        busiest = spent > busiest ? spent : busiest;
    }

    private void Think(NpcAgent agent)
    {
        if (!agent.IsAlive || agent.Tree is null || IsDressing(agent)) return;
        TellOutfit(agent);
        Sense(agent);
        UpdateNeeds(agent);
        Blackboard board = agent.Board;
        board.Set("health", agent.MaxHealth > 0 ? Math.Round((double)agent.Health / agent.MaxHealth, 2) : 0);
        board.Set("hosted", agent.Hosted);
        board.Set("armed", agent.WeaponMode != WeaponMode.None);
        FollowDay(agent);
        board.Set("activity", agent.Activity);
        if (board.Get("kill.at") is TimeSpan killed && now - killed > KillMemory) { board.Remove("kill"); board.Remove("kill.at"); }
        if (board.Get("talk.at") is TimeSpan asked && now - asked > TalkMemory) { board.Remove("talk"); board.Remove("talk.at"); }
        Thoughts++;
        agent.Tree.Tick(now);
    }

    /// <summary>
    /// A snapshot of all NPCs and players: positions, host, health, weapon (so trees make no calls per character).
    /// </summary>
    private void Scan()
    {
        bool withFar = scans++ % FarScanEvery == 0;
        Npc[] living = [.. agents.Where(a => a.State == AgentState.Alive && (withFar || !a.IsFar) && a.Npc is { IsValid: true }).Select(a => a.Npc!)];
        if (living.Length > 0)
        {
            foreach (NpcState state in server.Npcs.Snapshot(living))
            {
                if (!byNpc.TryGetValue(state.Npc, out NpcAgent? agent)) continue;
                if (!state.Exists) { agent.State = AgentState.Dead; agent.DiedAt = now; continue; }
                agent.Position = state.Position;
                agent.Hosted = state.Host is not null;
                agent.Host = state.Host;
                agent.Health = state.Health;
                agent.MaxHealth = state.MaxHealth;
                agent.WeaponMode = state.WeaponMode;
                agent.QueuedActions = state.PendingActions;
                if (state.IsDead && agent.State == AgentState.Alive) Kill(agent, null, null);
            }
        }
        neighbours.Clear();
        foreach (NpcAgent agent in agents)
        {
            if (agent.IsAlive) neighbours.Add(agent, agent.Position);
        }

        observers.Clear();
        Player[] players = [.. server.Players.Where(IsPlaying)];
        if (players.Length == 0) { MarkFar(); WatchUnconscious(); return; }
        foreach (CharacterState state in server.Snapshot(players))
        {
            if (state.Character is not Player player || !state.Exists) continue;
            bool armed = false;
            try { armed = state.IsSpawned && player.WeaponMode != WeaponMode.None; } catch (Exception e) when (e is GothicApiException or ObjectDisposedException) { }
            observers[player.Id] = new Observer(player, state.Position, state.IsSpawned && !state.IsDead, armed, SafeName(player));
        }
        MarkFar();
        WatchWeapons();
        WatchUnconscious();
    }

    private void MarkFar()
    {
        float farRadius = (float)Content.Settings.FarRadius;
        foreach (NpcAgent agent in agents)
        {
            bool isNear = false;
            foreach (Observer observer in observers.Values)
            {
                if (observer.Position.DistanceTo(agent.Position).Centimeters <= farRadius)
                {
                    isNear = true;
                    break;
                }
            }

            if (isNear && agent.IsFar)
            {
                agent.Wake = true;
            }

            agent.IsFar = !isNear;
        }
    }
}
