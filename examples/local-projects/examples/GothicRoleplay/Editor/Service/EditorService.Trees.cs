using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GothicRoleplay.Editor.Clients;

namespace GothicRoleplay.Editor;

/// <summary>Otwieranie, sprawdzanie i podmiana drzew.</summary>
public sealed partial class EditorService
{
    private void Open(IEditorClient client, Session session, string? kind, JsonElement payload)
    {
        switch (kind)
        {
            case "npc" when Agent(Int(payload, "npc")) is { } agent:
                Select(client, session, agent);
                OpenNpc(client, session, agent);
                break;
            case "tree" when Text(payload, "name") is { } name && director.Content.Trees.Find(name) is { } root:
                Dictionary<NodeDefinition, string> ids = EditorDocs.AssignIds(root);
                session.DocKind = "tree";
                session.DocKey = name;
                session.DocRoot = root;
                session.Ids = ids;
                client.Send("bte.doc", new JsonObject
                {
                    ["kind"] = "tree",
                    ["key"] = name,
                    ["title"] = name,
                    ["file"] = director.Content.Trees.SourceOf(name),
                    ["root"] = EditorDocs.ToEditor(root, ids, LoadLayout().GetValueOrDefault(name)),
                    ["scope"] = EditorDocs.ScopeOf(Agent(session.Agent)?.Spec, director.Content.Blocks),
                });
                break;
            default:
                Result(client, "bte.open", false, Tr("There is no such NPC or tree."));
                break;
        }
    }

    private void OpenNpc(IEditorClient client, Session session, NpcAgent agent)
    {
        NodeDefinition root = agent.RootDefinition ?? director.Compose(agent);
        Dictionary<NodeDefinition, string> ids = EditorDocs.AssignIds(root);
        session.DocKind = "npc";
        session.DocKey = agent.Index.ToString(CultureInfo.InvariantCulture);
        session.DocRoot = root;
        session.Ids = ids;
        client.Send("bte.doc", new JsonObject
        {
            ["kind"] = "npc",
            ["key"] = agent.Index,
            ["title"] = $"{agent.Name} — {agent.CustomLabel ?? Tr("behaviours of the character")}",
            ["custom"] = agent.CustomRoot is not null,
            ["root"] = EditorDocs.ToEditor(root, ids),
            ["scope"] = EditorDocs.ScopeOf(agent.Spec, director.Content.Blocks),
        });
    }

    private static NodeDefinition RootOf(JsonElement payload) =>
        payload.TryGetProperty("root", out JsonElement root) ? EditorDocs.FromEditor(root) : throw new FormatException(Tr("the tree (root) is missing."));

    private void Apply(IEditorClient client, Session session, JsonElement payload)
    {
        NodeDefinition root;
        try { root = RootOf(payload); }
        catch (TreeDefinitionException bad) { Result(client, "bte.apply", false, bad.Message, NodeId(bad)); return; }
        string kind = Text(payload, "kind") ?? "npc";
        NpcAgent? agent = Agent(Int(payload, "npc")) ?? Agent(session.Agent);
        if (agent is null) { Result(client, "bte.apply", false, Tr("Choose the NPC the tree should run on (the list on the left or 'In the crosshair').")); return; }
        string label = kind == "tree" ? "test: " + (Text(payload, "key") ?? Tr("tree")) : Tr("own tree");
        if (director.SetCustomRoot(agent, root, label) is { } error) { Result(client, "bte.apply", false, error.Message, NodeId(error)); return; }
        session.Agent = agent.Index;
        session.DocRoot = root;
        session.Ids = EditorDocs.AssignIds(root);
        client.Send("bte.npc", Describe(agent, client));
        Result(client, "bte.apply", true, Tr($"{agent.Name} follows the new tree ({EditorDocs.Walk(root).Count()} nodes)."));
    }

    private void Check(IEditorClient client, Session session, JsonElement payload)
    {
        NodeDefinition root;
        try { root = RootOf(payload); }
        catch (TreeDefinitionException error) { Result(client, "bte.check", false, error.Message, NodeId(error)); return; }
        NpcAgent? agent = Agent(Int(payload, "npc")) ?? Agent(session.Agent);
        if (director.TryBuild(root, agent, out TreeDefinitionException? failure) is { } built)
            Result(client, "bte.check", true, Tr($"The tree is correct: {BehaviorTree.BehaviorTree.Walk(built).Count()} nodes with its subtrees") + (agent is null ? "." : Tr($" (parameters: {agent.Name}).")));
        else Result(client, "bte.check", false, failure!.Message, NodeId(failure));
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex TreeName();

    private JsonObject Catalog() => catalog ??= EditorCatalog.Build(registry, director.Content);
}
