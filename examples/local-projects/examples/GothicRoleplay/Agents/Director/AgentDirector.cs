using GothicOnline.Api;

namespace GothicRoleplay.Agents;

/// <summary>
/// The heart of the gamemode: creates NPCs, takes a snapshot of the world every tick (one pass over the bridge for all NPCs
/// and players), and each agent thinks in its turn: senses → needs → schedule → tree tick. NPCs without a host (no player
/// nearby) live on in an off-screen simulation (movement and fight leaves have a version for it).
/// </summary>
public sealed partial class AgentDirector : IDisposable
{
    private static readonly TimeSpan ScanPeriod = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan GrudgeTime = TimeSpan.FromSeconds(25);
    private static readonly TimeSpan KillMemory = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan AlarmMemory = TimeSpan.FromSeconds(40);
    private static readonly TimeSpan TalkMemory = TimeSpan.FromSeconds(5);
    public const float TalkRange = 500;
    private const string DialogueKey = "dialogue";
    /// <summary>A sleeper wakes up only when an enemy comes this close (cm).</summary>
    private const float SleeperRange = 300;
    private static readonly TimeSpan ReportPeriod = TimeSpan.FromMinutes(2);

    private readonly Server server;
    private readonly List<IDisposable> subscriptions = [];
    private readonly List<NpcAgent> agents = [];
    private readonly HashSet<string> fallen = new(StringComparer.Ordinal);
    private readonly Dictionary<Npc, NpcAgent> byNpc = [];
    private readonly Dictionary<PlayerId, Observer> observers = [];
    private readonly Neighbours<NpcAgent> neighbours = new();
    private readonly List<NpcAgent> nearby = [];
    /// <summary>How far (cm) an NPC may have gone from where the last pass over the world saw it.</summary>
    private const float MovedSinceScan = 500;
    private Walking.Roads? roads;
    private TimeSpan now, nextScan, nextWorld, nextDebug, nextDayLength, nextReport = TimeSpan.FromMinutes(1), reportedAt;
    private long reportedThoughts;
    private TimeSpan busy, busiest;
    private int firstToThink, scans;
    private TimeSpan dayLength = TimeSpan.FromMinutes(100);
    private int nextIndex;
    private bool disposed;

    /// <summary>A player as the senses of NPCs see them (the last snapshot).</summary>
    public sealed record Observer(Player Player, Position Position, bool Alive, bool Armed, string Name);

    public AgentDirector(Server server, BehaviorContent content, NodeRegistry registry, Action<string> log)
    {
        this.server = server;
        Content = content;
        Registry = registry;
        Log = log;
        Commands = new NpcCommands(server);
    }

    public BehaviorContent Content { get; private set; }
    public NodeRegistry Registry { get; }
    public NpcCommands Commands { get; }
    /// <summary>Routes on the walk grid from the scan (/navscan).</summary>
    public Nav.NavRouter Nav { get; } = new();
    /// <summary>Roads of NPCs no client moves.</summary>
    public Walking.Roads Roads => roads ??= new Walking.Roads(Nav, GothicRoleplay.Nav.WayNet.Khorinis);
    public Action<string> Log { get; }
    public Blackboard Global { get; } = new();
    public IReadOnlyList<NpcAgent> Agents => agents;
    public TimeSpan Now => now;
    /// <summary>Players with the 3D preview of trees on (/bt view).</summary>
    public HashSet<PlayerId> Watchers { get; } = [];
    /// <summary>Players the senses of NPCs do not see (/ghost).</summary>
    public HashSet<PlayerId> Ghosts { get; } = [];
    /// <summary>Players with the editor open: their hero flies hidden under the camera, so NPCs do not see it either.</summary>
    public HashSet<PlayerId> Editing { get; } = [];
    /// <summary>
    /// Who offended whom: brawls and grudges of groups against players (by player name, until the server restarts).
    /// </summary>
    public SocialMemory Social { get; } = new();
    /// <summary>Guilds of players (player name → id from settings.json, guilds), set by the command /guild.</summary>
    public Dictionary<string, string> Guilds { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Relations of the player with this name (null: unknown). Given by the gamemode, which holds players and the database.
    /// </summary>
    public Func<string, PlayerRelations?> RelationsOf { get; set; } = _ => null;
    /// <summary>
    /// Whether a player is already in the world. NPCs do not see somebody who signs in or chooses a character.
    /// </summary>
    public Func<Player, bool> IsPlaying { get; set; } = _ => true;
    /// <summary>Points a player (nickname) has in a community thanks to others, so to the good name of a brotherhood.</summary>
    public Func<string, string, int> Support { get; set; } = (_, _) => 0;
    public Func<NpcInstance, PlayerVisual?> HumanLook { get; set; } = _ => null;
    /// <summary>
    /// Keys of characters killed for good: they do not respawn. Saved by the gamemode (Gamemode/World/Graves.cs).
    /// </summary>
    public IReadOnlyCollection<string> Fallen => fallen;
    /// <summary>A player killed somebody of a community for good.</summary>
    public event Action<NpcAgent, Player>? Murdered;
    /// <summary>How many thoughts (tree ticks) there were since the start: /stats.</summary>
    public long Thoughts { get; private set; }
    public TimeSpan ThinkTime { get; private set; }

    public void Dispose()
    {
        if (disposed) return;
        foreach (IDisposable subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
        DespawnAll();
        disposed = true;
    }
}
