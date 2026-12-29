using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>A round of a guard: posts visited one after another. A dialogue starts it with the action "patrol".</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Patrol
{
    public string Title { get; init; } = "";
    public List<PatrolPost> Posts { get; init; } = [];
    /// <summary>So close (cm) a post counts as visited.</summary>
    public double Reach { get; init; } = 500;
    /// <summary>For the whole round.</summary>
    public WorkPay Pay { get; init; } = new();
    public int Reputation { get; init; }

    /// <summary>Under this name the memory of the player keeps how many rounds they finished and when last.</summary>
    public static string DoneFact(string patrol) => $"patrol:{patrol}";

    internal void Check(RuleCatalog catalog)
    {
        LifeCheck.Demand(Title.Length > 0 && Posts.Count >= 2 && Reach > 0, Tr("needs 'title', at least two 'posts', and 'reach' greater than zero"));
        LifeCheck.Demand(Posts.TrueForAll(post => post.Name.Length > 0), Tr("every post needs a 'name'"));
        Pay.Check(catalog);
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PatrolPost
{
    public string Name { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }

    [JsonIgnore]
    public Position Position => new(X, Y, Z);
}
