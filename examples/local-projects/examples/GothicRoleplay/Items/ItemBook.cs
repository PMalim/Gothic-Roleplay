using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Items;

/// <summary>
/// All items with effects, stations and recipes. Files: gothic-items.json (from the game files, /items map), items.json
/// (ours) and crafting.json. An entry in items.json replaces the same entry of the game as a whole.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ItemBook
{
    public const string FileName = "items.json";
    public const string CraftingFileName = "crafting.json";
    public const string GameFileName = "gothic-items.json";

    private static readonly JsonSerializerOptions SaveOptions = new(Json.Options)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    public Dictionary<string, ItemAnimation> Animations { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, BonusDefinition> Bonuses { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ItemDefinition> Items { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, StationDefinition> Stations { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, RecipeDefinition> Recipes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public ItemDefinition? Find(string item) => Items.GetValueOrDefault(item);

    public ItemAnimation AnimationOf(ItemDefinition definition) =>
        definition.Animation is { } name ? Animations[name] : new ItemAnimation { Hand = ItemHand.None };

    /// <summary>The station a model from the game belongs to.</summary>
    public string? StationOf(string scheme) => Stations
        .FirstOrDefault(station => station.Value.Schemes.Contains(scheme, StringComparer.OrdinalIgnoreCase)).Key;

    public static ItemBook Load(ContentSet content)
    {
        ItemBook book = Merge(Read(content, GameFileName), Read(content, FileName), Read(content, CraftingFileName));
        book.Check();
        return book;
    }

    public static ItemBook Merge(params ReadOnlySpan<ItemBook> sources)
    {
        var book = new ItemBook();
        foreach (ItemBook source in sources)
        {
            Copy(source.Animations, book.Animations);
            Copy(source.Bonuses, book.Bonuses);
            Copy(source.Items, book.Items);
            Copy(source.Stations, book.Stations);
            Copy(source.Recipes, book.Recipes);
        }

        return book;
    }

    /// <summary>Written through a file next to it, so a reload never meets half a file.</summary>
    public void Save(string directory)
    {
        string path = Path.Combine(directory, GameFileName);
        string draft = path + ".tmp";
        File.WriteAllText(draft, JsonSerializer.Serialize(this, SaveOptions));
        File.Move(draft, path, overwrite: true);
    }

    public void Check()
    {
        foreach ((string name, ItemAnimation animation) in Animations)
        {
            animation.Check($"{FileName} → animations.{name}");
        }

        foreach ((string key, BonusDefinition bonus) in Bonuses)
        {
            bonus.Check($"{FileName} → bonuses.{key}");
        }

        foreach ((string key, StationDefinition station) in Stations)
        {
            station.Check($"{CraftingFileName} → stations.{key}", this);
        }

        foreach ((string key, RecipeDefinition recipe) in Recipes)
        {
            recipe.Check($"{CraftingFileName} → recipes.{key}", this);
        }

        foreach ((string item, ItemDefinition definition) in Items)
        {
            definition.Check($"{FileName} → items.{item}", this);
        }
    }

    private static void Copy<T>(Dictionary<string, T> source, Dictionary<string, T> target)
    {
        foreach ((string key, T value) in source)
        {
            target[key] = value;
        }
    }

    private static ItemBook Read(ContentSet content, string file)
    {
        if (content.Find(file) is not { } text)
        {
            return new ItemBook();
        }

        try
        {
            return JsonSerializer.Deserialize<ItemBook>(text, Json.Options) ?? new ItemBook();
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new InvalidDataException($"behaviors/{file}: {error.Message}", error);
        }
    }
}
