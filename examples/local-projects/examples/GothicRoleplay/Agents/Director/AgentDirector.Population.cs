using GothicRoleplay.WorldData;

namespace GothicRoleplay.Agents;

/// <summary>Who lives in the world: creating, removing and reloading characters.</summary>
public sealed partial class AgentDirector
{
    /// <summary>Removes everybody and places again each character that has its place in the world.</summary>
    public void Populate()
    {
        DespawnAll();
        SpawnResidents();
        int missing = agents.Count(a => a.Npc is null && !fallen.Contains(a.Key));
        Log($"World: {agents.Count - missing} NPCs, " + string.Join(", ", agents.Where(a => a.Npc is not null).GroupBy(a => a.Spec.Label).Select(g => $"{g.Key} ×{g.Count()}"))
            + (fallen.Count > 0 ? $"; {fallen.Count} killed for good" : "")
            + (missing > 0 ? $"; {missing} not created (is data.xml or its instance missing?)" : ""));
    }

    /// <summary>Characters that are not in the world yet.</summary>
    private void SpawnResidents()
    {
        HashSet<string> present = [.. agents.Select(agent => agent.Key)];
        foreach (Resident resident in Content.Khorinis.Residents.Where(resident => resident.IsPlaced && !present.Contains(resident.Key)))
        {
            Spawn(ResidentFactory.Create(resident, Content.Blocks));
        }
    }

    /// <summary>
    /// A copy of a character at a given place, e.g. a wolf summoned by a command. Its whole day happens there.
    /// </summary>
    /// <param name="fit">Changes in its sheet, e.g. more health.</param>
    public NpcAgent Summon(Resident resident, Position place, Func<Resident, Resident>? fit = null) =>
        Spawn(SpecOfSummoned(resident, place, fit), fit);

    private NpcSpec SpecOfSummoned(Resident resident, Position place, Func<Resident, Resident>? fit) =>
        ResidentFactory.Create((fit?.Invoke(resident) ?? resident).MovedTo(place), Content.Blocks) with { IsSummoned = true };

    private NpcAgent Spawn(NpcSpec spec, Func<Resident, Resident>? fit = null)
    {
        var agent = new NpcAgent(this, nextIndex++, spec) { Key = FreeKey(spec.Resident.Key), Fit = fit };
        agents.Add(agent);
        CreateNpc(agent);
        return agent;
    }

    private string FreeKey(string wanted)
    {
        string key = wanted;
        for (int number = 2; agents.Any(agent => agent.Key == key); number++)
        {
            key = $"{wanted}#{number}";
        }

        return key;
    }

    public void Despawn(NpcAgent agent)
    {
        try { agent.Tree?.Abort(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
        Content.Places.Release(agent);
        answers.RemoveAll(answer => answer.Who == agent || answer.To == agent);
        DestroyNpc(agent);
        agents.Remove(agent);
    }

    public void DespawnAll()
    {
        foreach (NpcAgent agent in agents.ToArray()) Despawn(agent);
        nextIndex = 0;
    }

    /// <summary>
    /// New content: every character gets its new sheet and tree. Only one whose look, name or gear changed is created again.
    /// </summary>
    public void Reload(BehaviorContent content)
    {
        foreach (NpcAgent agent in agents)
        {
            try { agent.Tree?.Abort(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
            agent.Tree = null;
        }

        Content = content;
        foreach (NpcAgent agent in agents.ToArray())
        {
            NpcSpec before = agent.Spec;
            // A summoned copy has a key with a number, but the card of the original.
            Resident? resident = content.Khorinis.Find(before.Resident.Key);
            if (resident is null || (!resident.IsPlaced && !before.IsSummoned))
            {
                Despawn(agent);
                continue;
            }

            agent.Spec = before.IsSummoned ? SpecOfSummoned(resident, before.Home, agent.Fit) : ResidentFactory.Create(resident, content.Blocks);
            agent.Task = null;
            if (!agent.IsAlive)
            {
                continue;
            }

            if (agent.Spec.Resident.HasOtherBody(before.Resident))
            {
                Respawn(agent);
            }
            else
            {
                BuildTree(agent);
            }
        }

        SpawnResidents();
    }
}
