using System.Globalization;
using GothicOnline.Commands;

namespace GothicRoleplay;

/// <summary>Commands of an observer: viewing and debugging trees.</summary>
public sealed partial class Gamemode
{
    private const int ChatLines = 14;

    [Command("bt", Permission = Accounts.AdminList.Permission, Description = "NPC tree: /bt (active branch), /bt full (whole, to the log and a file), /bt view (3D view), /bt <NPC id>")]
    private string Tree(Player caller, string? mode = null)
    {
        if (mode is "view")
        {
            bool on = director.Watchers.Add(caller.Id) || !director.Watchers.Remove(caller.Id);
            server.Network.Send(caller, new NpcDebugModeMessage(on));
            return on ? Tr("Tree above the NPC you look at: on.") : Tr("Tree above the NPC: off.");
        }
        NpcAgent? agent = mode is not null && mode != "full" ? ById(mode) : Selected(caller);
        if (agent?.Tree is not { } tree) return Tr("No NPC nearby (come closer, point at one or give an id: /bt 12).");
        if (mode == "full")
        {
            IReadOnlyList<string> all = tree.Dump(activeOnly: false);
            string file = Path.Combine(contentDirectory, "dumps", $"{agent.Index:000}-{Safe(agent.Name)}.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllLines(file, [agent.Spec.Card(director.Content.Blocks), "", .. all]);
            server.Log($"Tree of {agent}:\n" + string.Join('\n', all));
            return Tr($"{agent.Name}: {all.Count} nodes saved to behaviors/dumps/{Path.GetFileName(file)} and to the server log.");
        }
        caller.SendMessage(Texts.Title, Tr($"{agent.Name} ({agent.Spec.Label}): {tree.Name}, result: {tree.LastStatus?.ToString() ?? "-"}, activity: {agent.Activity}"));
        foreach (string line in tree.Dump(activeOnly: true).Take(ChatLines)) caller.SendMessage(Color(line), line);
        return "";
    }

    [Command("bb", Permission = Accounts.AdminList.Permission, Description = "blackboard of the nearest NPC")]
    private string Board(Player caller, string? id = null)
    {
        NpcAgent? agent = id is null ? Selected(caller) : ById(id);
        if (agent is null) return Tr("No NPC nearby.");
        caller.SendMessage(Texts.Title, Tr($"{agent.Name}: blackboard ({agent.Board.Values.Count} keys), world: {Global()}"));
        foreach (var chunk in agent.Board.Values.OrderBy(p => p.Key).Select(p => $"{p.Key}={Blackboard.Format(p.Value)}").Chunk(5))
            caller.SendMessage(Texts.Info, string.Join("  ", chunk));
        return "";
    }

    [Command("npc", Permission = Accounts.AdminList.Permission, Description = "sheet of the nearest NPC (gear and behaviours)")]
    private string Card(Player caller, string? id = null)
    {
        NpcAgent? agent = id is null ? Selected(caller) : ById(id);
        if (agent is null) return Tr("No NPC nearby.");
        foreach (string line in agent.Spec.Card(director.Content.Blocks).Split('\n')) caller.SendMessage(Texts.Info, line);
        return Tr($"agent #{agent.Index}, npc {agent.Npc?.Id.Value.ToString(CultureInfo.InvariantCulture) ?? "-"}, {(agent.Hosted ? "host: player" : "no host (simulated)")}, HP {agent.Health}/{agent.MaxHealth}");
    }

    [Command("nodes", Permission = Accounts.AdminList.Permission, Description = "nodes to be used in JSON (writes behaviors/NODES.md)")]
    private string Nodes(Player caller)
    {
        File.WriteAllText(Path.Combine(contentDirectory, "NODES.md"), registry.Describe());
        foreach (var category in registry.All.GroupBy(t => t.Category))
            caller.SendMessage(Texts.Info, $"{category.Key}: {string.Join(", ", category.Select(t => t.Name))}");
        return Tr("Parameters are described in behaviors/NODES.md");
    }

    [Command("stats", Permission = Accounts.AdminList.Permission, Description = "simulation statistics")]
    private string Stats(Player caller)
    {
        int alive = director.Agents.Count(a => a.IsAlive), hosted = director.Agents.Count(a => a.IsAlive && a.Hosted);
        double perThought = director.Thoughts == 0 ? 0 : director.ThinkTime.TotalMilliseconds * 1000 / director.Thoughts;
        return Tr($"NPCs: {director.Agents.Count} ({alive} alive, {hosted} hosted, {alive - hosted} simulated); thoughts: {director.Thoughts}, ") +
            Tr($"{perThought:0} us on average; {Global()}");
    }

    [Command("editor", Permission = Accounts.AdminList.Permission, Description = "tree editor in CEF (also F4): spawning NPCs, diagram, live test")]
    private string Editor(Player caller)
    {
        server.Network.Send(caller, new NpcEditorMessage(true));
        return Tr("Tree editor: F4 opens and closes it, Esc closes it.");
    }

    [Command("reload", Permission = Accounts.AdminList.Permission, Description = "reloads behaviors/ (also happens by itself after a file is saved)")]
    private string Reload(Player caller)
    {
        ReloadContent();
        return Tr("Reading the content again...");
    }
}
