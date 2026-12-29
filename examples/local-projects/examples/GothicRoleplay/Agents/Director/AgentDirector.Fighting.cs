namespace GothicRoleplay.Agents;

/// <summary>Walka w grupie i refleks.</summary>
public sealed partial class AgentDirector
{
    private const int SlowestReaction = 15;
    private const int FastestReaction = 80;

    private readonly StrikeTurns<Character, NpcAgent> strikes = new();

    /// <summary>Whether it is this one's turn to hit the target.</summary>
    public bool TakeStrike(NpcAgent agent, Character target) => strikes.Take(target, agent, now, Content.Settings.AttackersAtOnce);

    public void EndStrike(NpcAgent agent, Character target) => strikes.GiveUp(target, agent);

    /// <summary>Chance in % to react to a swing in time: grows with fighting skill.</summary>
    public static int ReactionOf(int skill) =>
        SlowestReaction + (FastestReaction - SlowestReaction) * Math.Clamp(skill, 0, 100) / 100;
}
