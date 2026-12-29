namespace GothicRoleplay.Life;

/// <summary>A job somebody has pinned to the board. The reward is taken from the author at once.</summary>
public sealed record Notice(long Id, string AuthorKey, string Author, string Title, string Text, int Reward, string TakerKey, string Taker, DateTimeOffset CreatedAt)
{
    public const int TitleLength = 48;
    public const int TextLength = 300;
    public const int MostReward = 100_000;

    public bool IsTaken => TakerKey.Length > 0;
}

/// <summary>A letter waits at the board until its receiver throws it away. Gold in it can be taken once.</summary>
public sealed record Letter(long Id, string ToKey, string From, string Text, int Gold, DateTimeOffset SentAt)
{
    public const int TextLength = 400;
    /// <summary>So many letters wait for one player; more do not fit in the box.</summary>
    public const int Most = 30;
}
