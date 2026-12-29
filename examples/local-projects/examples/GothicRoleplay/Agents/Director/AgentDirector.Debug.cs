using System.Globalization;
using System.Text;
using GothicOnline.Api;

namespace GothicRoleplay.Agents;

/// <summary>The /bt view preview and the report in the log.</summary>
public sealed partial class AgentDirector
{
    /// <summary>
    /// A log entry every <see cref="ReportPeriod"/>: time, how many NPCs live and have a host, the pace of thinking and what
    /// the village does (tree module → number of characters), so its life shows even on a server without players.
    /// </summary>
    private void Report()
    {
        NpcAgent[] alive = [.. agents.Where(a => a.IsAlive)];
        double seconds = Math.Max(1, (now - reportedAt).TotalSeconds);
        reportedAt = now;
        long thoughts = Thoughts - reportedThoughts;
        reportedThoughts = Thoughts;
        string doing = string.Join(", ", alive
            .Select(a => a.Tree?.ActivePath is { Count: > 1 } path
                ? path[1].Name + (path.Count > 2 && path[2] is UtilityOption option ? "/" + option.Name : "")
                : "—")
            .GroupBy(name => name)
            .OrderByDescending(group => group.Count())
            .Select(group => $"{group.Key} {group.Count()}"));
        // A handful of characters: say what each of them is doing.
        if (alive.Length <= 6) doing = string.Join("; ", alive.Select(a => $"{a.Name}: {a.Activity}, {a.Tree?.ActiveLeaf?.Name} {a.Tree?.ActiveLeaf?.Describe()}"));
        Log(Tr($"{Global.Get("time")}: {alive.Length}/{agents.Count} alive, {alive.Count(a => a.Hosted)} hosted ({alive.Count(a => a.Hosted && a.Gear.Waiting.Count > 0)} without gear), ") +
            Tr($"{thoughts / seconds:0} thoughts/s, {busy.TotalMilliseconds / seconds:0.0} ms of work per second, longest step {busiest.TotalMilliseconds:0.0} ms; {doing}"));
        busy = busiest = TimeSpan.Zero;
    }

    private void PublishDebug()
    {
        if (Watchers.Count == 0) return;
        float radius = (float)Content.Settings.DebugRadius;
        var described = new Dictionary<NpcAgent, NpcDebugMessage>();
        foreach (PlayerId id in Watchers.ToArray())
        {
            if (!observers.TryGetValue(id, out Observer? viewer)) continue;
            foreach (NpcAgent agent in agents)
            {
                if (!agent.IsAlive || agent.Position.DistanceTo(viewer.Position).Centimeters > radius) continue;
                if (!described.TryGetValue(agent, out NpcDebugMessage? message)) described[agent] = message = Describe(agent);
                server.Network.Send(viewer.Player, message, PacketReliability.Unreliable);
            }
        }
    }

    private NpcDebugMessage Describe(NpcAgent agent)
    {
        BehaviorTree.BehaviorTree? tree = agent.Tree;
        string path = tree?.ActivePathText(3) ?? "";
        string leaf = tree?.ActiveLeaf?.Describe() ?? "";
        string state = agent.Activity + (agent.Hosted ? "" : Tr(" | no host")) + (leaf.Length > 0 ? " | " + leaf : "");
        var needs = new StringBuilder();
        foreach (string need in agent.Spec.Resident.Needs.Keys)
            needs.Append(need).Append(' ').Append(agent.Need(need).ToString("0.00", CultureInfo.InvariantCulture)).Append("  ");
        needs.Append("HP ").Append(agent.Health).Append('/').Append(agent.MaxHealth);
        int[] rgb = Content.Settings.Colors.GetValueOrDefault(agent.Faction) ?? [230, 230, 230];
        return new NpcDebugMessage(agent.Npc!.Id.Value, Ascii($"{agent.Name} - {agent.Spec.Label}"), Ascii(path), Ascii(state), Ascii(needs.ToString()),
            ColorRgb.FromRgb(rgb.ElementAtOrDefault(0), rgb.ElementAtOrDefault(1), rgb.ElementAtOrDefault(2)));
    }
}
