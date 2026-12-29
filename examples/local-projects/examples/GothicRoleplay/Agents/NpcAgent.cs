namespace GothicRoleplay.Agents;

public enum AgentState { Pending, Alive, Dead }

/// <summary>
/// One NPC led by a tree: its specification, its blackboard, its tree and what the server knows about it from the last
/// snapshot (position, host, health, weapon mode).
/// </summary>
public sealed class NpcAgent
{
    private readonly Dictionary<int, bool> finished = [];

    internal NpcAgent(AgentDirector director, int index, NpcSpec spec)
    {
        Director = director;
        Index = index;
        Spec = spec;
        Random = new Random(unchecked(index * 7919 + 2026));
        Position = spec.Home;
    }

    public AgentDirector Director { get; }
    /// <summary>Number of the agent in this session (it survives respawns, unlike the id of the NPC in G2O).</summary>
    public int Index { get; }
    public NpcSpec Spec { get; internal set; }
    public Random Random { get; }
    public Blackboard Board { get; } = new();
    public BehaviorTree.BehaviorTree? Tree { get; internal set; }
    /// <summary>
    /// A tree from the CEF editor on trial instead of the behaviours of the character (null: its behaviours). Built with the
    /// same $parameters, it survives a reload of behaviors/ and a respawn.
    /// </summary>
    public NodeDefinition? CustomRoot { get; internal set; }
    /// <summary>Mode shown in the editor, e.g. "own tree" or "mode: wolf.life".</summary>
    public string? CustomLabel { get; internal set; }
    /// <summary>The definition the current tree was built from (the editor maps live nodes to its own by it).</summary>
    public NodeDefinition? RootDefinition { get; internal set; }
    public Npc? Npc { get; internal set; }
    public AgentState State { get; internal set; } = AgentState.Pending;
    public TimeSpan DiedAt { get; internal set; }
    /// <summary>Whoever summoned it decides about its return, e.g. a pack of wolves.</summary>
    public bool StaysDead { get; set; }
    /// <summary>An animal being slaughtered: the others of its kind do not mind.</summary>
    public bool IsSlaughtered { get; set; }
    /// <summary>What whoever summoned it changes in its sheet, also after a reload of the content.</summary>
    internal Func<WorldData.Resident, WorldData.Resident>? Fit { get; init; }

    // Last snapshot (AgentDirector.Scan).
    public Position Position { get; internal set; }
    public bool Hosted { get; internal set; }
    /// <summary>Where it last stood on the walk grid (in a bed it is off the grid).</summary>
    public Position? OnGrid { get; internal set; }
    public int Health { get; internal set; }
    public int MaxHealth { get; internal set; }
    public WeaponMode WeaponMode { get; internal set; }
    public int QueuedActions { get; internal set; }

    /// <summary>A lasting key of the character, the same after a restart: the database remembers relations by it.</summary>
    public string Key { get; internal set; } = "";
    public string Name => Spec.Name;
    public string Faction => Spec.Faction;
    public bool IsAlive => State == AgentState.Alive && Npc is { IsValid: true };
    /// <summary>What it uses in its routine, e.g. STOVE.</summary>
    public string Activity { get; internal set; } = "";
    public bool IsAsleep => Task?.IsSleep == true;
    /// <summary>The present task of the day.</summary>
    public WorldData.ResidentTask? Task { get; internal set; }
    /// <summary>Far from all players: thinks less often.</summary>
    public bool IsFar { get; internal set; }

    /// <summary>The G2O action a leaf of the tree waits for (one at a time; a new one clears the queue).</summary>
    public int? CurrentAction { get; internal set; }
    /// <summary>The animation leaving a pose (e.g. T_SIT_2_STAND) to play before the next action.</summary>
    public string? Posture { get; internal set; }
    /// <summary>An item being used (e.g. a rake): it has to be put away before the next action.</summary>
    public ItemInstance? Tool { get; internal set; }
    /// <summary>Scheme of the object in use (e.g. BEDHIGH): the character has to get up before the next action.</summary>
    public string? Mob { get; internal set; }

    /// <summary>Since when it cannot move.</summary>
    public Walking.StuckWatch Stuck { get; } = new();

    /// <summary>Fights, chases or is threatened: nothing moves it to another place then.</summary>
    public bool InCombat => WeaponMode != WeaponMode.None || Attackers.Count > 0 || Board.Has("threat");

    /// <summary>Several tries from the same place failed and there is no fight: it may hop over the obstacle.</summary>
    public bool MayHop => !InCombat && Stuck.Failures >= 2;

    /// <summary>Clothes and weapons the host still has to equip.</summary>
    public NpcGear Gear { get; } = new();

    /// <summary>The player whose client leads the NPC.</summary>
    internal Player? Host { get; set; }
    /// <summary>The client that already knows what this NPC wears.</summary>
    internal Player? OutfitKnownBy { get; set; }

    internal TimeSpan NextThink { get; set; }
    /// <summary>Until then it starts no new small talk.</summary>
    internal TimeSpan SilentUntil { get; set; }
    internal TimeSpan PreviewUntil { get; set; }
    internal bool Mounted { get; set; }
    internal bool Wake { get; set; }
    internal TimeSpan LastNeedsUpdate { get; set; }
    /// <summary>Who hurt the agent and when (senses: "attacker", "enemy").</summary>
    internal Dictionary<Character, TimeSpan> Attackers { get; } = [];

    /// <summary>Whom it chases and whom it has let go.</summary>
    internal Pursuit<Character> Pursuit { get; } = new();

    /// <summary>How close it gets to a big opponent.</summary>
    internal BodyContact<Character> Contact { get; } = new();

    /// <summary>How far a fight may lead it.</summary>
    internal FightPost Post { get; } = new();

    public string? Said { get; internal set; }
    public TimeSpan SaidAt { get; internal set; }

    internal void ActionFinished(int action, bool success)
    {
        Gear.ActionFinished(action, success);
        finished[action] = success;
        if (finished.Count > 64) finished.Remove(finished.Keys.Min());
        Wake = true;
    }

    public bool TakeFinished(int action, out bool success)
    {
        if (finished.Remove(action, out success)) return true;
        success = false;
        return false;
    }

    /// <summary>Puts the body in this place (the server moves NPCs without a host, or frees one that got stuck).</summary>
    internal void MoveBody(Position to)
    {
        if (Npc is not { IsValid: true } npc) return;
        npc.Position = to;
        Position = to;
    }

    internal void ResetActions()
    {
        finished.Clear();
        Stuck.Clear();
        CurrentAction = null;
        LeavePose();
    }

    /// <summary>
    /// Forgets the pose, the tool and the furniture without an action (the NPC lost its host: a new host starts from
    /// standing anyway).
    /// </summary>
    internal void LeavePose()
    {
        Posture = null;
        Tool = null;
        Mob = null;
    }

    public double Need(string need) => Board.Number("need." + need);

    public override string ToString() => $"{Name} ({Spec.Label}, npc {Npc?.Id.Value.ToString() ?? "-"})";
}
