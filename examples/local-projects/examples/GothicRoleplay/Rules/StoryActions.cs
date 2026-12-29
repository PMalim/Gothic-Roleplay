using System.Text.Json;
using System.Text.Json.Serialization;
using GothicRoleplay.Rules.Actions;

namespace GothicRoleplay.Rules;

/// <summary>One action. Costs and CanRun tell in advance whether the player has anything to pay with.</summary>
public sealed record ActionRule(Action<IStory> Run)
{
    public Action<RuleCatalog>? Check { get; init; }
    public IReadOnlyDictionary<string, int> Costs { get; init; } = new Dictionary<string, int>();
    public Func<IStoryView, bool>? CanRun { get; init; }
    /// <summary>The action takes the conversation over (a market) or ends it (an attack, moving away).</summary>
    public bool TakesOver { get; init; }
    /// <summary>The conversation ends after the answer of the character.</summary>
    public bool Ends { get; init; }

    /// <summary>The mission the action starts or hands in.</summary>
    public string Starts { get; init; } = "";
    public string Finishes { get; init; } = "";
    /// <summary>The market the action opens.</summary>
    public string Opens { get; init; } = "";
}

/// <summary>
/// Actions from the field "do": { "take": { "ITMI_GOLD": 10 }, "give": "ITFO_BEER" }, or a list of such objects when the
/// same action is needed twice. They run one after another, but only when the player can afford all of them.
/// </summary>
[JsonConverter(typeof(StoryActionsConverter))]
public sealed class StoryActions(IReadOnlyList<ActionRule> rules)
{
    public static readonly StoryActions None = new([]);

    public static IReadOnlyList<RuleKind<ActionRule>> Kinds { get; } =
    [
        .. ItemActions.All,
        .. RelationActions.All,
        .. MissionActions.All,
        .. PlayerActions.All,
        .. SceneActions.All,
        .. LifeActions.All,
    ];

    private static readonly Dictionary<string, RuleKind<ActionRule>> ByName =
        Kinds.ToDictionary(kind => kind.Name, StringComparer.OrdinalIgnoreCase);

    public bool IsEmpty => rules.Count == 0;
    public bool TakesOver => rules.Any(rule => rule.TakesOver);

    public bool Ends => rules.Any(rule => rule.Ends);

    public bool Starts(string mission) => rules.Any(rule => rule.Starts.Equals(mission, StringComparison.OrdinalIgnoreCase));

    public bool Finishes(string mission) => rules.Any(rule => rule.Finishes.Equals(mission, StringComparison.OrdinalIgnoreCase));

    public bool Opens(string market) => rules.Any(rule => rule.Opens.Equals(market, StringComparison.OrdinalIgnoreCase));

    public bool CanRun(IStoryView story) => IsPossible(story) && MissingFor(story).Count == 0;

    /// <summary>
    /// Whether the actions make sense now, e.g. the mission can be handed in. Whether the player can afford them is told by
    /// <see cref="MissingFor"/>.
    /// </summary>
    public bool IsPossible(IStoryView story) => rules.All(rule => rule.CanRun?.Invoke(story) ?? true);

    /// <summary>What and how much the player lacks to pay.</summary>
    public IReadOnlyDictionary<string, int> MissingFor(IStoryView story) => rules
        .SelectMany(rule => rule.Costs)
        .GroupBy(cost => cost.Key, cost => cost.Value, StringComparer.OrdinalIgnoreCase)
        .Select(cost => (Item: cost.Key, Missing: cost.Sum() - story.AmountOf(cost.Key)))
        .Where(cost => cost.Missing > 0)
        .ToDictionary(cost => cost.Item, cost => cost.Missing, StringComparer.OrdinalIgnoreCase);

    public void Run(IStory story)
    {
        foreach (ActionRule rule in rules)
        {
            rule.Run(story);
        }
    }

    public void Check(RuleCatalog catalog)
    {
        foreach (ActionRule rule in rules)
        {
            rule.Check?.Invoke(catalog);
        }
    }

    public static StoryActions Read(JsonElement json)
    {
        IEnumerable<JsonElement> steps = json.ValueKind == JsonValueKind.Array ? json.EnumerateArray() : [json];
        return new StoryActions([.. steps.SelectMany(RuleJson.Properties).Select(ReadRule)]);
    }

    private static ActionRule ReadRule(JsonProperty property) =>
        ByName.TryGetValue(property.Name, out RuleKind<ActionRule>? kind)
            ? RuleJson.Within(kind.Name, () => kind.Read(property.Value))
            : throw RuleJson.Unknown(Tr("such action"), property.Name, ByName.Keys);

    private sealed class StoryActionsConverter : JsonConverter<StoryActions>
    {
        public override StoryActions Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            StoryActions.Read(JsonElement.ParseValue(ref reader));

        public override void Write(Utf8JsonWriter writer, StoryActions value, JsonSerializerOptions options) =>
            throw new NotSupportedException("Actions are never written.");
    }
}
