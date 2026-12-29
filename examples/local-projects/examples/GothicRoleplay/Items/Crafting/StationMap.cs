using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Building;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Items;

/// <summary>
/// Where stations stand in the world. The file gothic-stations.json comes from the game files (/khorinis map).
/// </summary>
public sealed class StationMap
{
    public const string FileName = "gothic-stations.json";
    private const float Reach = 400;
    private const float Height = 300;

    public List<WorldStation> Stations { get; init; } = [];

    /// <summary>Objects placed with the F4 editor.</summary>
    [JsonIgnore]
    public BuiltBook Built { get; set; } = new();

    /// <summary>Those from the game and the placed ones.</summary>
    [JsonIgnore]
    public IEnumerable<WorldStation> All => Stations.Concat(Built.Stations);

    public bool IsNear(string scheme, Position position) => Nearest(scheme, position) is not null;

    /// <summary>The closest station of this kind within reach.</summary>
    public WorldStation? Nearest(string scheme, Position position) => All
        .Where(station => station.Scheme.Equals(scheme, StringComparison.OrdinalIgnoreCase)
            && Math.Abs(station.Y - position.Y) <= Height
            && Distance(station, position) <= Reach)
        .MinBy(station => Distance(station, position));

    private static float Distance(WorldStation station, Position position) =>
        MathF.Sqrt(MathF.Pow(station.X - position.X, 2) + MathF.Pow(station.Z - position.Z, 2));

    public static StationMap Load(ContentSet content, BuiltBook built)
    {
        try
        {
            StationMap map = content.Find(FileName) is { } text
                ? JsonSerializer.Deserialize<StationMap>(text, Json.Options) ?? new StationMap()
                : new StationMap();
            map.Built = built;
            return map;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"behaviors/{FileName}: {error.Message}", error);
        }
    }

    public void Save(string directory)
    {
        string path = Path.Combine(directory, FileName);
        string draft = path + ".tmp";
        File.WriteAllText(draft, JsonSerializer.Serialize(this, Json.Options));
        File.Move(draft, path, overwrite: true);
    }
}
