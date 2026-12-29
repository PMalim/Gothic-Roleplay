using System.Globalization;
using System.Text.Json.Nodes;
using GothicRoleplay.Editor.Clients;

namespace GothicRoleplay.Editor;

/// <summary>The live view: active nodes and the state of the NPC.</summary>
public sealed partial class EditorService
{
    private void Update(TimeSpan now)
    {
        if (sessions.Count == 0 || now < nextLive) return;
        nextLive = now + TimeSpan.FromMilliseconds(250);
        bool list = now >= nextList;
        if (list) nextList = now + TimeSpan.FromSeconds(1);
        foreach ((IEditorClient client, Session session) in sessions)
        {
            if (!session.Open) continue;
            try
            {
                if (list)
                {
                    SendList(client);
                    SendMobs(client);
                }

                if (Agent(session.Agent) is not { } agent) continue;
                client.Send("bte.live", Live(session, agent));
                if (list) client.Send("bte.npc", Describe(agent, client));
            }
            catch (Exception error) when (error is GothicApiException or ObjectDisposedException) { }
        }
    }

    private JsonObject Live(Session session, NpcAgent agent)
    {
        var nodes = new JsonObject();
        BehaviorTree.BehaviorTree? tree = agent.Tree;
        if (tree is not null && session.Ids is { } ids)
        {
            long frame = tree.Context.Frame;
            var best = new Dictionary<string, (int Status, long Age)>();
            foreach (Node node in BehaviorTree.BehaviorTree.Walk(tree.Root))
            {
                if (!node.IsRunning && node.LastFrame < 0) continue;
                int status = node.IsRunning ? 0 : node.LastStatus == NodeStatus.Success ? 1 : 2;
                long age = node.IsRunning ? 0 : frame - node.LastFrame;
                foreach (NodeDefinition source in node.Sources)
                {
                    if (!ids.TryGetValue(source, out string? id)) continue;
                    if (!best.TryGetValue(id, out var current) || (status == 0 && current.Status != 0) || (current.Status != 0 && age < current.Age))
                        best[id] = (status, age);
                }
            }
            foreach ((string id, (int status, long age)) in best) nodes[id] = new JsonArray(status, Math.Min(age, 999));
            // The overview shows subtrees unfolded: states inside them, by path; only what it still highlights.
            if (session.DocKind == "npc")
            {
                foreach ((Node node, string id) in EditorDocs.Paths(tree.Root, source => ids.GetValueOrDefault(source) ?? LibraryIds.GetValueOrDefault(source)))
                {
                    if (!node.IsRunning && (node.LastFrame < 0 || frame - node.LastFrame > 8)) continue;
                    if (id.Contains('>')) nodes[id] = new JsonArray(node.IsRunning ? 0 : node.LastStatus == NodeStatus.Success ? 1 : 2, node.IsRunning ? 0 : frame - node.LastFrame);
                }
            }
        }
        var board = new JsonArray();
        foreach ((string key, object? value) in agent.Board.Values.Where(p => p.Value is not null).OrderBy(p => p.Key, StringComparer.Ordinal).Take(80))
            board.Add(new JsonArray(key, Blackboard.Format(value)));
        var world = new JsonObject();
        foreach ((string key, object? value) in director.Global.Values.Where(p => p.Value is not null)) world[key] = Blackboard.Format(value);
        bool stale = session.DocKind == "npc" && session.DocKey == agent.Index.ToString(CultureInfo.InvariantCulture) && !ReferenceEquals(session.DocRoot, agent.RootDefinition);
        return new JsonObject
        {
            ["i"] = agent.Index,
            ["alive"] = agent.IsAlive,
            ["nodes"] = nodes,
            ["path"] = tree?.ActivePathText() ?? "",
            ["leaf"] = tree?.ActiveLeaf?.Describe() ?? "",
            ["activity"] = agent.Activity,
            ["hosted"] = agent.Hosted,
            ["health"] = $"{agent.Health}/{agent.MaxHealth}",
            ["board"] = board,
            ["world"] = world,
            ["stale"] = stale,
        };
    }

    private Dictionary<NodeDefinition, string>? libraryIds;

    /// <summary>Ids of the nodes of all named trees (the same the page got in the catalogue).</summary>
    private Dictionary<NodeDefinition, string> LibraryIds
    {
        get
        {
            if (libraryIds is not null) return libraryIds;
            libraryIds = new Dictionary<NodeDefinition, string>(ReferenceEqualityComparer.Instance);
            foreach (string name in director.Content.Trees.Names)
                foreach ((NodeDefinition definition, string id) in EditorDocs.AssignIds(director.Content.Trees.Find(name)!)) libraryIds[definition] = id;
            return libraryIds;
        }
    }
}
