using GothicRoleplay.Items;

namespace GothicRoleplay.Rules;

/// <summary>What the progress of a mission depends on.</summary>
public interface IGoalView
{
    int AmountOf(string item);
    /// <summary>A fact remembered about the player; 0: nothing like that has happened.</summary>
    int Recall(string fact);

    /// <summary>How many times the player held this dialogue: "id" or "character/id".</summary>
    int TimesSaid(string dialogue);
}

/// <summary>
/// What requirements know about the player, the character they talk to and the world. In the game it is the live state, in
/// tests a stand-in.
/// </summary>
public interface IStoryView : IGoalView
{
    string Guild { get; }
    int Health { get; }
    int MaxHealth { get; }
    bool IsArmed { get; }
    double PlayHours { get; }
    bool Wears(string item);
    int ValueOf(PlayerAttribute attribute);
    bool Knows(string recipe);
    bool HasBonus(string bonus);

    Attitude Attitude { get; }
    /// <summary>Score of the relation: guild, reputation and affinity together.</summary>
    /// <param name="npc">Key of the character; empty: the speaker.</param>
    int ScoreOf(string npc);
    /// <param name="npc">Key of the character; empty: the speaker.</param>
    int TalksWith(string npc);
    /// <summary>Affinity of the character with this key; empty: of the speaker.</summary>
    int AffinityOf(string npc);
    /// <summary>Reputation in a community; empty: in the one the speaker belongs to.</summary>
    int ReputationIn(string community);
    bool IsDead(string npc);
    /// <summary>The speaker leads their community, or stands in for a leader who is dead or was never named.</summary>
    bool IsLeader { get; }

    MissionState StateOf(string mission);
    /// <summary>Whether the player can take it now: for the first time, or again when the mission repeats.</summary>
    bool CanStart(string mission);
    /// <summary>How much time has passed since the last change of the fact; null: never.</summary>
    TimeSpan? TimeSince(string fact);

    int Level { get; }
    /// <summary>Learning points not used yet.</summary>
    int Points { get; }
    /// <summary>Gold owed for crimes in this community; empty: in the one the speaker belongs to.</summary>
    int FineIn(string community);
    /// <summary>Gold earned and not paid yet; empty: in the community of the speaker.</summary>
    int WageIn(string community);
    bool IsIll { get; }
    bool Rents(string room);
    bool HasHorse { get; }
    /// <summary>On a round of the guard now.</summary>
    bool IsOnPatrol { get; }
    /// <summary>The chance in percent to steal from the speaker; -1: there is nothing to steal now.</summary>
    int PocketChance { get; }

    /// <summary>The player stands in this area (areas.json).</summary>
    bool IsIn(string area);
    /// <summary>These beasts have come and at least one is alive.</summary>
    bool AreBeastsHere(string visit);
    /// <summary>How many beasts of this visit the player killed and has not been paid for.</summary>
    int BountiesOf(string visit);

    /// <summary>Minute of the day in the game.</summary>
    int Minute { get; }
    /// <summary>What the speaker uses in their routine, e.g. STOVE.</summary>
    string Activity { get; }
    /// <summary>A random number from 0 to 1.</summary>
    double Roll();
}

public enum MissionState
{
    /// <summary>The player does not have it.</summary>
    None,
    /// <summary>In progress, and something is still missing.</summary>
    Active,
    /// <summary>Everything is done, it can be handed in.</summary>
    Ready,
    Done,
}
