namespace GothicRoleplay.Agents;

/// <summary>Friendly characters bring unconscious players round.</summary>
public sealed partial class AgentDirector
{
    /// <summary>Whoever lies on another floor is out of sight.</summary>
    private const float RescueHeight = 400;

    private readonly Rescues rescues = new();

    /// <summary>Whether a player lies unconscious and waits for help. Given by the gamemode.</summary>
    public Func<Player, bool> IsUnconscious { get; set; } = _ => false;

    /// <summary>A character has just healed an unconscious player.</summary>
    public event Action<NpcAgent, Player>? BroughtRound;

    private void WatchUnconscious()
    {
        string[] down = [.. observers.Values.Where(observer => !observer.Alive && !Hidden(observer.Player) && IsUnconscious(observer.Player)).Select(observer => observer.Name)];
        if (down.Length > 0 || rescues.IsAnybodyDown)
        {
            rescues.Update(down, now);
        }
    }

    /// <summary>The unconscious player this character should help now, and where they lie; null: nobody.</summary>
    public (Player Player, Position Place)? SomeoneToRescue(NpcAgent agent)
    {
        if (!rescues.IsAnybodyDown || !IsFreeToRescue(agent))
        {
            return null;
        }

        RescueRules rules = Content.Settings.Rescue;
        foreach (Observer observer in observers.Values)
        {
            if (Math.Abs(observer.Position.Y - agent.Position.Y) <= RescueHeight
                && rescues.MayHelp(agent.Key, observer.Name, observer.Position.DistanceTo(agent.Position).Centimeters, now, rules)
                && AttitudeOf(agent, observer.Name) <= rules.Attitude)
            {
                return (observer.Player, observer.Position);
            }
        }

        return null;
    }

    public void StartRescue(NpcAgent agent, Player player) => rescues.Begin(agent.Key, SafeName(player), now);

    public void GiveUpRescue(NpcAgent agent, Player player) => rescues.GiveUp(agent.Key, SafeName(player), now);

    public void FinishRescue(NpcAgent agent, Player player) => BroughtRound?.Invoke(agent, player);

    /// <summary>Nobody else has brought the player round yet, and the player has not left.</summary>
    public bool NeedsRescue(Player player) => player.IsValid && observers.ContainsKey(player.Id) && rescues.IsDown(SafeName(player));

    private static bool IsFreeToRescue(NpcAgent agent) =>
        agent is { IsAlive: true, IsAsleep: false, InCombat: false, Mounted: false }
        && !agent.Spec.Resident.IsBeast
        && !agent.Board.Has("enemy")
        && !agent.Board.Has(DialogueKey);
}
