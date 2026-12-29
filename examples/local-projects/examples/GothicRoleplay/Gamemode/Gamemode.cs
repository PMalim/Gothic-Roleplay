using GothicRoleplay.Editor;
using GothicRoleplay.Nodes;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// Gothic Roleplay: NPCs live in Khorinis. Every character has its sheet: a list of behaviours (ready blocks from
/// behaviors/blocks.json and own ones) and a day. NPCs remember who beat them (SocialMemory) and look at the guild of the
/// player. Trees can be watched above the heads of NPCs (/bt view) and debugged (/bt, /bb, /npc). JSON files reload on the
/// fly.
/// </summary>
public sealed partial class Gamemode : IGamemode
{
    private Server server = null!;
    private AgentDirector director = null!;
    private EditorService? editor;
    private Nav.NavScanner navScanner = null!;
    private NodeRegistry registry = null!;
    private FileSystemWatcher? watcher;
    private string contentDirectory = "";
    private int reloadVersion;

    public void Start(Server server)
    {
        this.server = server;
        server.Network.Register<NpcDebugModeMessage>();
        server.Network.Register<NpcDebugMessage>();
        server.Network.Register<NpcSayMessage>();
        server.Network.Register<NpcEditorMessage>();

        contentDirectory = FindContent();
        LoadLanguage();
        registry = CreateRegistry(server.Log);
        BehaviorContent content = StartContent();
        int nodes = AgentDirector.Validate(content, registry);
        server.Log($"Gothic Roleplay: {content.Khorinis.Residents.Count} characters, {content.Blocks.Blocks.Count} behaviour blocks, {content.Trees.Names.Count()} trees ({nodes} nodes), " +
            $"{content.Places.All.Count} places, {registry.All.Count()} node types. Source: {contentSource}");

        WarnAbout(content);
        director = new AgentDirector(server, content, registry, server.Log);
        director.Start();
        StartAdmins();
        editor = new EditorService(server, director, registry, contentStore) { MayUse = IsAdmin };
        editor.Start();
        StartBuilding();
        StartInventory();
        StartItems();
        StartInstances();
        StartPlayers();
        StartAccounts();
        StartPeople();
        StartBans();
        StartRelations();
        StartCharacterWindow();
        StartTerritories();
        StartGraves();
        StartDialogues();
        StartRiding();
        StartTrade();
        StartMissions();
        StartFields();
        StartStamina();
        StartBeds();
        StartPickups();
        StartLife();
        StartSpeech();
        StartPanel();
        navScanner = new Nav.NavScanner(server, () => director.Content, director.Nav, Path.Combine(Path.GetDirectoryName(contentDirectory)!, "nav"));

        server.Commands.HelpCommand = "help";
        server.Commands.Messages = Texts.Commands;
        server.Commands.Register(this);

        server.Events.Initialized.Subscribe(director.Populate);
        server.Events.PlayerJoined.Subscribe(e => Join(e.Player));
        StartUnconscious();
        StartRising();
        if (server.IsHotReload)
        {
            // Initialized and PlayerJoined ran before this version was loaded: rebuild the village and re-attach the players.
            director.Populate();
            foreach (Player player in server.Players) server.Network.Send(player, new NpcDebugModeMessage(false));
        }
        Watch();
    }

    /// <summary>The palette of nodes: general (the engine) and those of NPCs (this gamemode).</summary>
    public static NodeRegistry CreateRegistry(Action<string> log)
    {
        var registry = new NodeRegistry();
        BuiltinNodes.Register(registry, log);
        NpcNodes.Register(registry);
        return registry;
    }

    private void Join(Player player)
    {
        if (TurnAway(player))
        {
            return;
        }

        string key = KeyFor(player);
        if (store is not null)
        {
            EnterLobby(player, key);
        }

        PrepareBody(player);
        player.Spawn();
        if (store is null)
        {
            EnterAsGuest(player, key);
        }
    }

    /// <summary>Setting the world makes the client load it anew, even when the player is already in it.</summary>
    private static void MoveToWorld(Player player, string world)
    {
        if (!IsSameWorld(player.World.Value, world))
        {
            player.World = new WorldName(world);
        }
    }

    internal static bool IsSameWorld(string? current, string wanted) =>
        current is not null && current.Replace('/', '\\').Equals(wanted.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase);

    private void PrepareBody(Player player)
    {
        player.Instance = NpcInstance.Hero;
        MoveToWorld(player, director.Content.Settings.World);
        player.MaxHealth = 1000;
        player.Health = 1000;
        // Nobody comes back by themselves: Gamemode/Players/Unconscious.
        player.SetRespawnDelay(null);
        Place(player);
    }

    /// <summary>
    /// Without a database there are no accounts: the player enters at once and the character disappears on leaving.
    /// </summary>
    private void EnterAsGuest(Player player, string key)
    {
        var character = new PlayerCharacter(key, player.Name) { CountedAt = server.Clock.Elapsed };
        characters[player.Id] = character;
        TakeInventory(player, character, StartInventoryOf(isFemale: false));
        PreparePlayer(player);
        Introduce(player, key);
        Welcome(player);
        EnterLife(player);
    }

    private void Welcome(Player player)
    {
        player.SendMessage(ColorRgb.Gold, Tr("Khorinis is alive: farms, the city, the monastery and camps. Each of them remembers what you did to their people. /khorinis lists the groups."));
        player.SendMessage(ColorRgb.White, Tr("T: talk (Tab: speech, whisper, shout; Page Up and Page Down: IC, global and OOC chat). Left Ctrl: talk to somebody or pick up. L: mission journal. Esc: menu, relations and settings. /help"));
        if (IsAdmin(player))
        {
            player.SendMessage(ColorRgb.White, Tr("F4: editor of the world and of the characters."));
        }

    }

    private void Place(Player player)
    {
        PointDef spawn = director.Content.Settings.Spawn;
        player.Position = spawn.ToPosition();
        player.SetAngle(new Angle(spawn.Angle), false);
    }

    public void Stop()
    {
        StopRiding();
        StopPanel();
        StopPlayers();
        StopBonuses();
        StopFields();
        watcher?.Dispose();
        editor?.Dispose();
        director?.Dispose();
        server.Log("Gothic Roleplay: stopped, NPCs removed.");
    }
}
