using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>A reward for beasts or bandits of one pack, shown on the notice board.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Wanted
{
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";
    /// <summary>Whom to kill: a key from "packs".</summary>
    public string Pack { get; init; } = "";
    public int Count { get; init; } = 1;
    /// <summary>Who pays; reputation grows there.</summary>
    public string Community { get; init; } = "";
    public int Gold { get; init; }
    public int Experience { get; init; }
    public int Reputation { get; init; }
    /// <summary>The same player can earn it again after so many real hours.</summary>
    public double Hours { get; init; } = 24;

    public static string KilledFact(string wanted) => $"wanted:{wanted}";

    public static string PaidFact(string wanted) => $"wantedPaid:{wanted}";

    /// <param name="paid">How long ago the reward was paid; null: never.</param>
    public bool IsOpen(TimeSpan? paid) => paid is not { } passed || passed.TotalHours >= Hours;

    internal void Check(LifeBook book, RuleCatalog catalog)
    {
        LifeCheck.Demand(Title.Length > 0 && Count >= 1 && Gold >= 0 && Experience >= 0 && Hours >= 0, Tr("needs 'title', 'count' at least 1, and rewards and 'hours' not negative"));
        LifeCheck.Demand(book.Packs.ContainsKey(Pack), Tr($"there is no pack '{Pack}'"));
        RuleCatalog.Demand(Community.Length > 0 ? [Community] : [], catalog.Communities, Tr("community"));
    }
}
