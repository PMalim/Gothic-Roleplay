namespace GothicRoleplay.Nodes;

/// <summary>
/// A line above the head (a random one from the list). "{player}", "{name}" and "{target}" are filled in. Always Success.
/// </summary>
public sealed class Say(IReadOnlyList<string> lines, TimeSpan duration, string? about) : NpcNode(null)
{
    private string last = "";

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        string text = lines[agent.Random.Next(lines.Count)].Replace("{name}", agent.Name);
        if (text.Contains("{player}") || text.Contains("{target}"))
        {
            string who = context.Read(about ?? "player") switch
            {
                Player player when player.IsValid => SafeName(player),
                Npc npc when agent.Director.AgentOf(npc) is { } other => other.Name,
                _ => Tr("wanderer"),
            };
            text = text.Replace("{player}", who).Replace("{target}", who);
        }
        last = text;
        agent.Director.Say(agent, text, duration);
        return NodeStatus.Success;
    }

    private static string SafeName(Player player)
    {
        try { return player.Name; } catch (Exception e) when (e is ObjectDisposedException or GothicApiException) { return Tr("wanderer"); }
    }

    public override string Describe() => last.Length > 0 ? Tr($"'{last}'") : $"{lines.Count} kwestii";
}
