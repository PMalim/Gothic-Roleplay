using System.Text.Json.Serialization;

namespace GothicRoleplay.Rules;

/// <summary>
/// How many times and how often one player can repeat something: { "times": 3, "minutes": 60 }. Without fields: at will.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RepeatRule
{
    public static readonly RepeatRule Once = new() { Times = 1 };

    /// <summary>At most this many times; 0: without a limit.</summary>
    public int Times { get; init; }
    /// <summary>A break of so many real minutes.</summary>
    public double Minutes { get; init; }

    /// <param name="count">How many times it has happened.</param>
    /// <param name="since">How much time has passed since the last one; null: unknown.</param>
    public bool Allows(int count, TimeSpan? since) =>
        count == 0 || ((Times == 0 || count < Times) && (since is not { } passed || passed.TotalMinutes >= Minutes));

    public void Check()
    {
        if (Times < 0 || Minutes < 0)
        {
            throw new InvalidDataException(Tr("'repeat' cannot have negative numbers"));
        }
    }
}
