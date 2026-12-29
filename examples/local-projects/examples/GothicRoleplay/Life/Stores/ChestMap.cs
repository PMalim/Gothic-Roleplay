using System.Text.Json;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Life;

/// <summary>behaviors/gothic-chests.json: the chests of the game with their locks and contents. Made from the game files (/khorinis map).</summary>
public sealed class ChestMap
{
    public const string FileName = "gothic-chests.json";

    public List<WorldChest> Chests { get; init; } = [];

    /// <summary>Content saved before chests existed does not have the file.</summary>
    public static ChestMap Load(ContentSet content)
    {
        try
        {
            return content.Find(FileName) is { } text
                ? JsonSerializer.Deserialize<ChestMap>(text, Json.Options) ?? new ChestMap()
                : new ChestMap();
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
