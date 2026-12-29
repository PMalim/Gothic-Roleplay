namespace GothicRoleplay.Generation;

/// <summary>behaviors/settings.json: the world, the time of day, factions and guilds.</summary>
public sealed class Settings
{
    public string World { get; init; } = @"NEWWORLD\NEWWORLD.ZEN";
    /// <summary>Where a player (observer) appears.</summary>
    public PointDef Spawn { get; init; } = new();
    public List<StartItem> StartItems { get; init; } = [];
    public double ThinkSeconds { get; init; } = 0.3;
    public double SightRadius { get; init; } = 2000;
    public double DebugRadius { get; init; } = 3500;
    public double SpeechRadius { get; init; } = 2500;
    public double RespawnSeconds { get; init; } = 45;
    /// <summary>The hour the world starts at (null: the time of the server stays).</summary>
    public string? StartTime { get; init; } = "07:30";
    public string NightFrom { get; init; } = "22:00";
    public string NightTo { get; init; } = "06:00";
    public double WalkSpeed { get; init; } = 160;
    public double RunSpeed { get; init; } = 420;
    /// <summary>An NPC that cannot move for this many seconds outside a fight is placed a bit further on its way.</summary>
    public double UnstickSeconds { get; init; } = 15;
    /// <summary>Relations: faction → (faction or "player") → hostile / fear / hunt / friend / neutral.</summary>
    public Dictionary<string, Dictionary<string, Relation>> Factions { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Colour of the label of a faction in the 3D preview (r, g, b).</summary>
    public Dictionary<string, int[]> Colors { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Guilds of players: id → name and how factions treat a member who has done nothing wrong yet.</summary>
    public Dictionary<string, GuildDef> Guilds { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The guild of a new player (an id from <see cref="Guilds"/>).</summary>
    public string DefaultGuild { get; init; } = "";
    /// <summary>Farms, cities and camps: id → the factions they consist of, and allies.</summary>
    public Dictionary<string, Relations.CommunityDef> Communities { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Relations.RelationRules Relations { get; init; } = new();

    private Dictionary<string, string>? communityOfFaction;

    /// <summary>The community the faction belongs to; empty: none.</summary>
    public string CommunityOf(string faction)
    {
        if (communityOfFaction is null)
        {
            var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string id, Relations.CommunityDef community) in Communities)
            {
                foreach (string member in community.Factions)
                {
                    found[member] = id;
                }
            }

            communityOfFaction = found;
        }

        return communityOfFaction.GetValueOrDefault(faction, "");
    }

    public SpeechSettings Speech { get; init; } = new();
    /// <summary>
    /// A brawl dies down this many seconds after the last strike of the player (without their weapon drawn nearby).
    /// </summary>
    public double FightSeconds { get; init; } = 25;
    /// <summary>A player with a weapon in hand closer than this (cm) to somebody of the group keeps the brawl going.</summary>
    public double FightRadius { get; init; } = 1500;
    /// <summary>
    /// A player the group holds a grudge against, with a weapon in hand closer than this (cm), starts the brawl again.
    /// </summary>
    public double ProvokeRadius { get; init; } = 1500;
    /// <summary>From this distance NPCs run to an alarm (cm).</summary>
    public double AlarmRadius { get; init; } = 8000;
    /// <summary>How many of the group run to help from further than a chase may lead them.</summary>
    public int HelpersAtOnce { get; init; } = 8;
    /// <summary>
    /// No fight leads an NPC further (cm) than this from where it should be. One that does not catch up with its target
    /// gives up after this many seconds.
    /// </summary>
    public double ChaseRadius { get; init; } = 2000;
    public double ChaseSeconds { get; init; } = 15;
    /// <summary>
    /// For this many seconds after giving up it does not chase the same person but returns. When hit it defends itself at
    /// once.
    /// </summary>
    public double ChaseRestSeconds { get; init; } = 30;
    [System.Text.Json.Serialization.JsonIgnore]
    public Agents.PursuitRules Chase => new(ChaseRadius, TimeSpan.FromSeconds(ChaseSeconds), TimeSpan.FromSeconds(ChaseRestSeconds));
    /// <summary>How long they remember a beating and a killing (game hours).</summary>
    public double GrudgeHours { get; init; } = 24;
    public double MurderHours { get; init; } = 72;
    /// <summary>A resident of a community killed by a player does not return, and the community hunts the killer.</summary>
    public bool PermanentDeath { get; init; } = true;
    public Trading.TradeRules Trade { get; init; } = new();
    public StaminaRules Stamina { get; init; } = new();
    public Players.BedRules Bed { get; init; } = new();
    public GreetingRules Greetings { get; init; } = new();
    public RescueRules Rescue { get; init; } = new();
    /// <summary>How many NPCs beat one target at once; the rest wait for their turn.</summary>
    public int AttackersAtOnce { get; init; } = 2;
    /// <summary>What an NPC answers when another NPC speaks to it.</summary>
    public List<string> SmallTalk { get; init; } = [];
    /// <summary>Further than this (cm) from every player NPCs think <see cref="FarSlowdown"/> times less often.</summary>
    public double FarRadius { get; init; } = 9000;
    public double FarSlowdown { get; init; } = 8;
}
