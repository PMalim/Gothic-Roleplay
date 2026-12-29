using System.Text.Json.Serialization;
using GothicRoleplay.Life;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Building;

/// <summary>behaviors/built.json: objects added to the world with the F4 editor.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class BuiltBook
{
    public const string FileName = "built.json";
    public const int MostThings = 3000;

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, BuiltThing> Things { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Those that can be used.</summary>
    [JsonIgnore]
    public IEnumerable<WorldStation> Stations => Things.Values.Where(thing => thing.Kind == BuiltKind.Mob).Select(thing => thing.Station);

    public void Check()
    {
        LifeCheck.Demand(Things.Count <= MostThings, Tr($"there can be {MostThings} objects"));
        foreach ((string id, BuiltThing thing) in Things)
        {
            LifeCheck.Within($"things.{id}", thing.Check);
        }
    }
}
