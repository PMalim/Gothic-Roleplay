using System.Text.Json.Serialization;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Life;

/// <summary>life.json, rules: numbers of everyday life. Every part is one entry in the panel.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LifeRules
{
    public LevelRules Levels { get; init; } = new();
    public CrimeRules Crime { get; init; } = new();
    public HungerRules Hunger { get; init; } = new();
    public AilmentRules Ailments { get; init; } = new();
    public StableRules Stable { get; init; } = new();
    public CompanyRules Guilds { get; init; } = new();
    public NoticeRules Board { get; init; } = new();
    public ServiceRules Service { get; init; } = new();
    public TheftRules Theft { get; init; } = new();
    public StallRules Stalls { get; init; } = new();
    public ColdRules Cold { get; init; } = new();
    public SleepRules Sleep { get; init; } = new();
    public WeatherRules Weather { get; init; } = new();
    public FaithRules Faith { get; init; } = new();
    public LivestockRules Livestock { get; init; } = new();

    internal void Check(RuleCatalog catalog)
    {
        Levels.Check();
        Crime.Check();
        Hunger.Check();
        Ailments.Check();
        Stable.Check();
        Guilds.Check();
        Board.Check();
        Service.Check(catalog);
        Theft.Check(catalog);
        Stalls.Check();
        Cold.Check();
        Sleep.Check();
        Weather.Check();
        Faith.Check();
        Livestock.Check(catalog);
    }
}
