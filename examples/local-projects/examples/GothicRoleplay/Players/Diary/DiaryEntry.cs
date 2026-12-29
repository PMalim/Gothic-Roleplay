namespace GothicRoleplay.Players.Diary;

/// <summary>One change of a character. Subject: an item, a character, a community, a mission or a fact, by the kind.</summary>
/// <param name="Result">The value after the change.</param>
/// <param name="Source">What caused it (names: <see cref="DiaryCause"/>); empty: unknown.</param>
/// <param name="Detail">Which one: an id of the market, mission, dialogue and so on.</param>
public sealed record DiaryEntry(DateTimeOffset At, string Kind, string Subject, int Change, int Result, string Source, string Detail);

/// <summary>What is written down. The names are in the database and on the page of the panel.</summary>
public static class DiaryKinds
{
    public const string Item = "item";
    public const string Reputation = "reputation";
    public const string Affinity = "affinity";
    public const string Vendetta = "vendetta";
    public const string MissionStarted = "mission-started";
    public const string MissionFinished = "mission-finished";
    public const string MissionDropped = "mission-dropped";
    public const string Recipe = "recipe";
    public const string Attribute = "attribute";
    public const string Guild = "guild";
    public const string Death = "death";
    public const string Fact = "fact";
}
