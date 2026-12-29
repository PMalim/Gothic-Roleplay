using GothicRoleplay.Items;
using GothicRoleplay.Players.Diary;
using GothicRoleplay.Players.Looks;

namespace GothicRoleplay.Players;

/// <summary>
/// A player in the world: identity, relations and acquaintances. One object from joining the server to leaving.
/// </summary>
public sealed partial class PlayerCharacter(string key, string nickname)
{
    public const int PeopleLimit = 500;
    public const int DescriptionLength = 600;
    public const int DescriptionLines = 20;

    private readonly Dictionary<PlayerAttribute, int> raised = [];
    private readonly HashSet<string> recipes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, KnownPerson> people = new(StringComparer.Ordinal);

    public string Key { get; } = key;
    public string Nickname { get; } = nickname;
    /// <summary>Null: a guest on a server without a database.</summary>
    public long? AccountId { get; set; }
    public CharacterLook? Look { get; set; }
    /// <summary>Written by the player; others nearby can read it.</summary>
    public string Description { get; set; } = "";
    /// <summary>Where the character comes from (id from prologue.json); perks depend on it.</summary>
    public string? Home { get; set; }
    /// <summary>Who the character was before (id from prologue.json).</summary>
    public string? Calling { get; set; }
    /// <summary>The equipped things last known (slot → item).</summary>
    public IReadOnlyDictionary<string, string> Gear { get; set; } = new Dictionary<string, string>();
    public TimeSpan GearSettlesAt { get; set; }
    /// <summary>Lies without health until somebody heals them. Saved as zero health.</summary>
    public bool IsUnconscious { get; set; }
    public PlayerRelations Relations { get; private set; } = new();
    public IReadOnlyDictionary<string, KnownPerson> People => people;
    /// <summary>How much attributes were raised for good by items.</summary>
    public IReadOnlyDictionary<PlayerAttribute, int> Raised => raised;
    /// <summary>Recipes remembered (keys from crafting.json).</summary>
    public IReadOnlySet<string> Recipes => recipes;
    /// <summary>Facts from conversations, counters and the progress of missions.</summary>
    public PlayerMemory Memory { get; } = new();
    public Missions.MissionLog Missions { get; } = new();
    /// <summary>Null: not counted yet, so full.</summary>
    public Stamina? Stamina { get; set; }
    public long PlaySeconds { get; private set; }
    public TimeSpan CountedAt { get; set; }

    /// <summary>
    /// Whether we know the saved state. Until then the player must not be saved, because an empty state would replace the
    /// real one (e.g. after a failure of the database).
    /// </summary>
    public bool IsLoaded { get; private set; }
    public bool IsLoading { get; set; }
    /// <summary>
    /// After a reload of the gamemode the player already stands somewhere, so they do not return to the saved place.
    /// </summary>
    public bool KeepsBody { get; init; }

    public void Restore(PlayerRecord? record)
    {
        IsLoaded = true;
        if (record is null)
        {
            return;
        }

        Relations = new PlayerRelations(record.Npcs, record.Communities, record.Vendettas);
        PlaySeconds += record.PlaySeconds;
        Description = record.Description;
        Home = record.Home;
        Calling = record.Calling;
        if (record.Stamina is { } stamina)
        {
            // The real limit comes from the settings with the first update.
            Stamina = new Stamina(stamina, Math.Max(stamina, Stamina?.Maximum ?? 0));
        }

        foreach ((PlayerAttribute attribute, int amount) in record.Raised)
        {
            Raise(attribute, amount);
        }

        recipes.UnionWith(record.Recipes);
        Missions.Restore(record.Missions);
        Missions.RestoreDone(GothicRoleplay.Missions.MissionBook.DoneIn(record.Memory));
        Memory.Restore(record.Memory);
        people.Clear();

        foreach (KnownPerson person in record.People)
        {
            people[person.Key] = person;
        }
    }

    public void Raise(PlayerAttribute attribute, int amount)
    {
        raised[attribute] = raised.GetValueOrDefault(attribute) + amount;
        if (amount != 0)
        {
            Diary.Note(DiaryKinds.Attribute, attribute.ToString(), amount, raised[attribute]);
        }
    }

    /// <summary>Returns false when the player already knows this recipe.</summary>
    public bool Learn(string recipe)
    {
        if (!recipes.Add(recipe))
        {
            return false;
        }

        Diary.Note(DiaryKinds.Recipe, recipe, 1, 1);
        return true;
    }

    public bool Unlearn(string recipe)
    {
        if (!recipes.Remove(recipe))
        {
            return false;
        }

        Diary.Note(DiaryKinds.Recipe, recipe, -1, 0);
        return true;
    }

    public void ForgetRecipes()
    {
        foreach (string recipe in recipes.ToArray())
        {
            Unlearn(recipe);
        }
    }

    public bool ForgetPerson(string person) => people.Remove(person);

    public void CountTime(TimeSpan now)
    {
        long seconds = (long)(now - CountedAt).TotalSeconds;
        PlaySeconds += seconds;
        CountedAt += TimeSpan.FromSeconds(seconds);
    }

    /// <summary>An empty entry (no name, relation and note) means "forget".</summary>
    public bool Remember(KnownPerson person, bool isEmpty)
    {
        if (isEmpty)
        {
            return people.Remove(person.Key);
        }

        if (!people.ContainsKey(person.Key) && people.Count >= PeopleLimit)
        {
            return false;
        }

        people[person.Key] = person;
        return true;
    }
}
