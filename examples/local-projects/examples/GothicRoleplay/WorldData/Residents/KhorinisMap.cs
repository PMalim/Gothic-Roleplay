using System.Text.Json;
using GothicRoleplay.Characters;
using GothicRoleplay.Storage;

namespace GothicRoleplay.WorldData;

/// <summary>
/// behaviors/khorinis.json: residents of the whole Khorinis taken from the game files by the command /khorinis map.
/// </summary>
public sealed class KhorinisMap
{
    public const string FileName = "khorinis.json";

    public List<Resident> Residents { get; init; } = [];
    /// <summary>All items of the game: instance → name, price, kind and description.</summary>
    public Dictionary<string, ItemInfo> Items { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public Resident? Find(string key) => Residents.FirstOrDefault(resident => resident.Key == key);

    public Resident? OfInstance(string instance) =>
        Residents.FirstOrDefault(resident => resident.Instance.Equals(instance, StringComparison.OrdinalIgnoreCase));

    public static KhorinisMap Load(ContentSet content)
    {
        if (content.Find(FileName) is not { } text)
        {
            return new KhorinisMap();
        }

        try
        {
            KhorinisMap map = JsonSerializer.Deserialize<KhorinisMap>(text, Json.Options) ?? new KhorinisMap();
            map.Check();
            map.GiveBehaviors();
            return map;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"behaviors/{FileName}: {error.Message}", error);
        }
    }

    /// <summary>Written through a file next to it, so a reload never meets half a file.</summary>
    public void Save(string directory)
    {
        string path = Path.Combine(directory, FileName);
        string draft = path + ".tmp";
        File.WriteAllText(draft, JsonSerializer.Serialize(new KhorinisMap { Residents = [.. Residents.Select(WithoutEveryday)], Items = Items }, Json.Options));
        File.Move(draft, path, overwrite: true);
    }

    private void GiveBehaviors()
    {
        for (int i = 0; i < Residents.Count; i++)
        {
            if (Residents[i].Behaviors.Count == 0)
            {
                Residents[i] = Residents[i] with { Behaviors = [.. BlockBook.Everyday.Select(block => new CharacterBehavior { Block = block })] };
            }
        }
    }

    private static Resident WithoutEveryday(Resident resident) =>
        resident.Behaviors.All(behavior => behavior.With is null) && resident.Behaviors.Select(behavior => behavior.Block).SequenceEqual(BlockBook.Everyday)
            ? resident with { Behaviors = [] }
            : resident;

    private void Check()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (Resident resident in Residents)
        {
            if (resident.Key.Length == 0 || resident.Instance.Length == 0 || resident.Day.Count == 0 || !keys.Add(resident.Key))
            {
                throw new InvalidDataException($"behaviors/{FileName}: incomplete or repeated resident '{resident.Key}'.");
            }
        }
    }
}
