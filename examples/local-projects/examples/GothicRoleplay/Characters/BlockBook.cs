using System.Text.Json;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Characters;

/// <summary>behaviors/blocks.json: ready blocks of behaviours characters are made of, and the lines of professions.</summary>
public sealed class BlockBook
{
    public const string FileName = "blocks.json";

    public Dictionary<string, BehaviorBlock> Blocks { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, ProfessionDef> Professions { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>What a resident from the game does when nobody gave it another list, the most important first.</summary>
    public static IReadOnlyList<string> Everyday { get; } = 
    [
        "NPC_AI_DEFEND", "NPC_AI_SHEATHE_WEAPON", "NPC_AI_CONVERSE", "NPC_AI_RESCUE", "NPC_AI_TALK", "NPC_AI_SHUN", "NPC_AI_WARN", "NPC_AI_GREET", "NPC_AI_DAY",
    ];

    public BehaviorBlock? Find(string id) => Blocks.GetValueOrDefault(id);

    public static BlockBook Load(ContentSet content) => Read<BlockBook>(content, FileName);

    internal static T Read<T>(ContentSet content, string file) where T : new()
    {
        if (content.Find(file) is not { } text)
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(text, Json.Options) ?? new T();
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"behaviors/{file}: {error.Message}", error);
        }
    }
}
