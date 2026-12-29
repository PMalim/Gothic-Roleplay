using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Editor.Clients;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Editor;

/// <summary>
/// The tree editor in the game (the CEF page <c>cef://bt-editor.html</c>, F4). The player picks or creates an NPC, arranges
/// its tree from nodes on a canvas and runs it at once ("Apply"); the live view highlights running nodes and shows the
/// blackboard. Named trees from behaviors/trees can be opened, tested on the chosen NPC and saved to files.
/// <para>
/// Events page → server: bte.hello, bte.close, bte.select, bte.pick, bte.open, bte.apply, bte.check, bte.save, bte.mode,
/// bte.spawn, bte.act, bte.need, bte.bb, bte.time, bte.mob.save, bte.mob.remove, bte.mob.raise,
/// bte.build.save, bte.build.remove. Server → page: bte.init,
/// bte.npcs, bte.mobs, bte.built, bte.npc, bte.doc, bte.live, bte.result, bte.reloaded. Messages above the CEF limit (16 KiB) go in "bte.part" pieces.
/// </para>
/// </summary>
public sealed partial class EditorService : IDisposable
{
    private static readonly string[] Events =
        ["bte.hello", "bte.close", "bte.select", "bte.pick", "bte.open", "bte.apply", "bte.check", "bte.save", "bte.mode", "bte.spawn", "bte.act", "bte.need", "bte.bb", "bte.time",
        "bte.mob.save", "bte.mob.remove", "bte.mob.raise", "bte.build.save", "bte.build.remove"];
    private static readonly JsonDocumentOptions DeepJson = new() { MaxDepth = 256 };

    private readonly Server server;
    private readonly AgentDirector director;
    private readonly NodeRegistry registry;
    private readonly ContentStore contentStore;
    private readonly List<IDisposable> subscriptions = [];
    private readonly Dictionary<IEditorClient, Session> sessions = [];
    private readonly Dictionary<PlayerId, PlayerEditorClient> players = [];
    private JsonObject? catalog;
    /// <summary>Whether a player in the game may use the editor. The web panel has its own password.</summary>
    public required Func<Player, bool> MayUse { get; init; }
    private TimeSpan nextLive, nextList;

    private sealed class Session
    {
        public bool Open;
        public int? Agent;
        public string? DocKind;
        public string? DocKey;
        public NodeDefinition? DocRoot;
        public Dictionary<NodeDefinition, string>? Ids;
        public readonly Dictionary<int, Incoming> Parts = [];
    }

    private sealed class Incoming(string name, int count)
    {
        public string Name { get; } = name;
        public string?[] Data { get; } = new string?[count];
        public int Received { get; set; }
        public int Length { get; set; }
    }

    internal EditorService(Server server, AgentDirector director, NodeRegistry registry, ContentStore contentStore)
    {
        this.server = server;
        this.director = director;
        this.registry = registry;
        this.contentStore = contentStore;
    }

    public void Start()
    {
        subscriptions.Add(server.Cef.On<JsonElement>("bte.part", (player, payload) => { if (IsLetIn(player, "bte.part")) ReceivePart(ClientOf(player), payload); }));
        foreach (string name in Events) subscriptions.Add(server.Cef.On<JsonElement>(name, (player, payload) => { if (IsLetIn(player, name)) Dispatch(ClientOf(player), name, payload); }));
        StartFalls();
        subscriptions.Add(server.Events.Tick.Subscribe(e => Update(e.Elapsed)));
        subscriptions.Add(server.Events.PlayerDisconnected.Subscribe(e =>
        {
            landedAt.Remove(e.Player.Id);
            if (players.Remove(e.Player.Id, out PlayerEditorClient? client)) Leave(client);
        }));
    }

    /// <summary>The page opens in the client at once, so somebody who may not use it gets it closed.</summary>
    private bool IsLetIn(Player player, string request)
    {
        if (!director.IsPlaying(player))
        {
            return false;
        }

        if (MayUse(player))
        {
            return true;
        }

        if (request == "bte.hello")
        {
            server.Network.Send(player, new NpcEditorMessage(false));
        }

        return false;
    }

    /// <summary>
    /// New content of behaviors/ (hot reload): a new catalogue and a refresh of open trees for players with the editor open.
    /// </summary>
    public void ContentReloaded(string message, bool ok)
    {
        catalog = null;
        libraryIds = null;
        foreach ((IEditorClient client, Session session) in sessions)
        {
            if (!session.Open) continue;
            if (ok) client.Send("bte.init", Catalog());
            if (ok) SendBuilt(client);
            client.Send("bte.reloaded", new JsonObject { ["ok"] = ok, ["text"] = message });
        }
    }

    /// <summary>A message from a page outside the game; call on the game thread.</summary>
    public void Receive(IEditorClient client, string name, JsonElement payload)
    {
        if (name == "bte.part") ReceivePart(client, payload);
        else if (Events.Contains(name)) Dispatch(client, name, payload);
    }

    public void Leave(IEditorClient client) => sessions.Remove(client);

    private PlayerEditorClient ClientOf(Player player)
    {
        if (!players.TryGetValue(player.Id, out PlayerEditorClient? client)) players[player.Id] = client = new PlayerEditorClient(server, player);
        return client;
    }

    private Session SessionOf(IEditorClient client)
    {
        if (!sessions.TryGetValue(client, out Session? session)) sessions[client] = session = new Session();
        return session;
    }

    public void Dispose()
    {
        foreach (IDisposable subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
        sessions.Clear();
        players.Clear();
    }
}
