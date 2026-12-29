namespace GothicRoleplay.Relations;

/// <summary>
/// settings.json, relations: how much the deeds of a player change and from which score an NPC changes its behaviour.
/// </summary>
public sealed class RelationRules
{
    public const int Limit = 100;

    public int Talk { get; init; } = 2;
    /// <summary>Conversations cannot raise the affinity higher.</summary>
    public int TalkLimit { get; init; } = 30;
    public double TalkCooldownMinutes { get; init; } = 10;
    public int Hit { get; init; } = -8;
    public int Kill { get; init; } = -60;
    /// <summary>Killing somebody the community considers an enemy (e.g. a wolf).</summary>
    public int EnemyKill { get; init; } = 5;
    /// <summary>Affinity of whoever gave the mission after it is abandoned.</summary>
    public int AbandonMission { get; init; } = -5;
    /// <summary>Which part of a change of an NPC's affinity goes to its community.</summary>
    public double CommunityShare { get; init; } = 0.5;
    /// <summary>How much negative relations return to zero during a game day.</summary>
    public int RecoverPerDay { get; init; } = 12;
    public int FriendAt { get; init; } = 40;
    public int ColdAt { get; init; } = -20;
    public int HostileAt { get; init; } = -60;

    public Attitude AttitudeFor(int score)
    {
        if (score >= FriendAt)
        {
            return Attitude.Friend;
        }

        if (score <= HostileAt)
        {
            return Attitude.Hostile;
        }

        return score <= ColdAt ? Attitude.Cold : Attitude.Neutral;
    }

    public int PointsOf(Attitude attitude) => attitude switch
    {
        Attitude.Friend => FriendAt,
        Attitude.Cold => ColdAt,
        Attitude.Hostile or Attitude.Attack => HostileAt,
        _ => 0,
    };
}
