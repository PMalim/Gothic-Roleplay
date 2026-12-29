namespace GothicRoleplay.Agents;

/// <summary>
/// Who may hit one target now. The rest of the group waits with weapons raised instead of walking into each other. Logic
/// only, without the server.
/// </summary>
public sealed class StrikeTurns<TTarget, TFighter> where TTarget : notnull where TFighter : notnull
{
    private static readonly TimeSpan TurnTime = TimeSpan.FromSeconds(2.5);
    private readonly Dictionary<TTarget, Dictionary<TFighter, TimeSpan>> turns = [];

    /// <summary>Takes a turn or keeps the one it has. Whoever stops fighting loses it.</summary>
    public bool Take(TTarget target, TFighter fighter, TimeSpan now, int atOnce)
    {
        if (!turns.TryGetValue(target, out Dictionary<TFighter, TimeSpan>? fighters))
        {
            turns[target] = fighters = [];
        }

        foreach ((TFighter other, TimeSpan until) in fighters.ToArray())
        {
            if (until <= now)
            {
                fighters.Remove(other);
            }
        }

        if (!fighters.ContainsKey(fighter) && fighters.Count >= atOnce)
        {
            return false;
        }

        fighters[fighter] = now + TurnTime;
        return true;
    }

    /// <summary>Gives the turn away after its strike, so somebody else hits.</summary>
    public void GiveUp(TTarget target, TFighter fighter)
    {
        if (turns.TryGetValue(target, out Dictionary<TFighter, TimeSpan>? fighters) && fighters.Remove(fighter) && fighters.Count == 0)
        {
            turns.Remove(target);
        }
    }

    public void Forget(TTarget target) => turns.Remove(target);
}
