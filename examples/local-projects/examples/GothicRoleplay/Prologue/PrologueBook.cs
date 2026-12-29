using System.Text.Json.Serialization;
using GothicRoleplay.Generation;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Prologue;

/// <summary>behaviors/prologue.json: the first scene of a new character and the answers it is made of.</summary>
public sealed class PrologueBook
{
    public const string FileName = "prologue.json";
    /// <summary>More would not fit on the screen.</summary>
    public const int MostAnswers = 9;

    public PrologueScene Scene { get; init; } = new();

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, HomeDefinition> Homes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, CallingDefinition> Callings { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Without anything to choose from there is nothing to play.</summary>
    public bool IsPlayed => Scene.Enabled && Homes.Count > 0 && Callings.Count > 0;

    /// <summary>Facts the world remembers about the answers, e.g. for requirements of dialogues.</summary>
    public IEnumerable<string> Facts => [.. Homes.Keys.Select(HomeFact), .. Callings.Keys.Select(CallingFact)];

    public static string HomeFact(string home) => $"home.{home}";

    public static string CallingFact(string calling) => $"calling.{calling}";

    /// <summary>A home removed from the content, or none, gives nothing.</summary>
    public OriginPerks PerksOf(string? home) => HomeOf(home)?.Perks ?? OriginPerks.None;

    public HomeDefinition? HomeOf(string? home) => home is null ? null : Homes.GetValueOrDefault(home);

    public CallingDefinition? CallingOf(string? calling) => calling is null ? null : Callings.GetValueOrDefault(calling);

    public void Check(RuleCatalog catalog)
    {
        Demand(Homes.Count <= MostAnswers && Callings.Count <= MostAnswers, Tr($"at most {MostAnswers} homes and callings fit on the screen"));
        if (Scene.Clothes.Item.Length > 0)
        {
            CheckItems([Scene.Clothes], catalog, "scene");
        }

        if (IsPlayed)
        {
            Demand(Scene.Captain.Length > 0 && Scene.AskHome.Length > 0 && Scene.AskCalling.Length > 0, Tr("the scene needs 'captain', 'askHome' and 'askCalling'"));
        }

        foreach ((string id, HomeDefinition home) in Homes)
        {
            string where = $"homes.{id}";
            Demand(home.Name.Length > 0 && home.Player.Length > 0, Tr($"{where}: 'name' and 'player' cannot be empty"));
            Demand(home.Perks.IsCorrect, Tr($"{where}: multipliers must be from 0 to 10, and stamina from -1000 to 1000"));
            Demand(home.Reputation.Values.All(value => value is >= -100 and <= 100), Tr($"{where}: reputation is from -100 to 100"));
            Within(where, () => RuleCatalog.Demand(home.Reputation.Keys, catalog.Communities, Tr("group")));
            if (home.Guild.Length > 0)
            {
                Within(where, () => RuleCatalog.Demand([home.Guild], catalog.Guilds, Tr("guild")));
            }
        }

        foreach ((string id, CallingDefinition calling) in Callings)
        {
            string where = $"callings.{id}";
            Demand(calling.Name.Length > 0 && calling.Player.Length > 0, Tr($"{where}: 'name' and 'player' cannot be empty"));
            CheckItems(calling.Items, catalog, where);
            Within(where, () => RuleCatalog.Demand(calling.Recipes, catalog.Book.Recipes.Keys, Tr("recipe")));
        }
    }

    private static void CheckItems(IReadOnlyCollection<StartItem> items, RuleCatalog catalog, string where)
    {
        foreach (StartItem item in items)
        {
            Demand(item.Item.Length > 0 && item.Amount > 0, Tr($"{where}: '{item.Item}' x {item.Amount} is not correct"));
            Demand(!item.Wear || StartKit.SlotOf(item.Item) is not null, Tr($"{where}: '{item.Item}' cannot be worn"));
        }

        Within(where, () => RuleCatalog.Demand(items.SelectMany(item => new[] { item.Item, item.Female }).Where(item => item.Length > 0), catalog.Items, Tr("item")));
    }

    private static void Within(string where, Action check)
    {
        try
        {
            check();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"{where}: {error.Message}", error);
        }
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem + ".");
        }
    }
}
