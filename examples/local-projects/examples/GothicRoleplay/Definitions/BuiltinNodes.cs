using System.Text.Json;

namespace GothicRoleplay.Definitions;

/// <summary>General nodes of the engine: composites, decorators, utility and blackboard leaves.</summary>
public static class BuiltinNodes
{
    public static void Register(NodeRegistry r, Action<string> log)
    {
        string Flow = Tr("1. Flow"), Decorators = Tr("2. Decorators"), Utility = Tr("3. Utility AI"), Data = Tr("4. Blackboard and time");

        r.Add("Sequence", Flow, NodeArity.Many, Tr("Children one after another, a failure stops them (AND)."), Tr("`abort`: None / Self, `resume` s: when interrupted, returns to its step if no more time than this has passed"),
            (a, c, _) => new Sequence(null, c, a.Enum("abort", AbortType.None), a.Has("resume") ? a.Seconds("resume") : null));
        r.Add("Selector", Flow, NodeArity.Many, Tr("The first child that does not fail (priorities from the top, OR)."), "`abort`: None / LowerPriority",
            (a, c, _) => new Selector(null, c, a.Enum("abort", AbortType.None)));
        r.Add("Parallel", Flow, NodeArity.Many, Tr("All children at once."), "`success`: One / All (All), `failure`: One / All (One)",
            (a, c, _) => new ParallelComposite(null, c, a.Enum("success", ParallelPolicy.All), a.Enum("failure", ParallelPolicy.One)));
        r.Add("RandomSelector", Flow, NodeArity.Many, Tr("Selector in random order."), "—", (_, c, _) => new RandomComposite(null, c, sequence: false));
        r.Add("RandomSequence", Flow, NodeArity.Many, Tr("Sequence in random order."), "—", (_, c, _) => new RandomComposite(null, c, sequence: true));
        r.Add("WeightedRandom", Flow, NodeArity.Many, Tr("Draws one child by weights."), Tr("`weights`: [numbers] (equal)"),
            (a, c, _) => new WeightedRandom(null, c, a.NumberList("weights")));

        r.Add("Inverter", Decorators, NodeArity.One, Tr("Swaps success and failure."), "—", (_, c, _) => new Inverter(null, c[0]));
        r.Add("Succeeder", Decorators, NodeArity.One, Tr("Always a success (an optional step)."), "—", (_, c, _) => new ForceResult(null, c[0], NodeStatus.Success));
        r.Add("Failer", Decorators, NodeArity.One, Tr("Always a failure."), "—", (_, c, _) => new ForceResult(null, c[0], NodeStatus.Failure));
        r.Add("Repeat", Decorators, NodeArity.One, Tr("Repeats the child."), Tr("`count` (-1 = endless), `untilFailure` (false)"),
            (a, c, _) => new Repeat(null, c[0], a.Int("count", -1), a.Bool("untilFailure", false)));
        r.Add("Retry", Decorators, NodeArity.One, Tr("Tries again after a failure."), "`attempts` (3)", (a, c, _) => new Retry(null, c[0], Math.Max(1, a.Int("attempts", 3))));
        r.Add("Cooldown", Decorators, NodeArity.One, Tr("Blocks the child for some time after it ends."), "`seconds`, `onlyAfterSuccess` (false)",
            (a, c, _) => new Cooldown(null, c[0], a.Seconds("seconds"), a.Bool("onlyAfterSuccess", false)));
        r.Add("TimeLimit", Decorators, NodeArity.One, Tr("Stops the child after some time (failure)."), "`seconds`", (a, c, _) => new TimeLimit(null, c[0], a.Seconds("seconds")));
        r.Add("Chance", Decorators, NodeArity.One, Tr("Enters with a probability."), "`p` 0..1", (a, c, _) => new Probability(null, c[0], Math.Clamp(a.Number("p"), 0, 1)));
        r.Add("Once", Decorators, NodeArity.One, Tr("Once in the life of the agent."), "—", (_, c, _) => new Once(null, c[0]));
        r.Add("Guard", Decorators, NodeArity.One, Tr("Runs the child as long as the condition `if` is met (checked every tick)."), Tr("`if`: a condition node"),
            (a, c, b) => new Guard(null, c[0], b.BuildInline(a, "if")));

        r.Add("UtilitySelector", Utility, NodeArity.Many, Tr("Chooses the option with the highest score (children: Option)."), "`interval` s (2), `margin` (0.1)",
            (a, c, _) => new UtilitySelector(null, c, a.Seconds("interval", 2), a.Number("margin", 0.1)));
        r.Add("Option", Utility, NodeArity.One, Tr("Utility option: score = weight * product of curve(source)."),
            Tr("`weight` (1), `considerations`: [\"need:hunger\" or { `source`, `curve`: linear/quadratic/inverse/logistic/step, `slope`, `exponent`, `offset`, `threshold` }]"),
            (a, c, b) => new UtilityOption(null, c[0], a.Number("weight", 1), Considerations(a, b)));

        r.Add("Wait", Data, NodeArity.Leaf, Tr("Waits (random within the range)."), Tr("`seconds`: a number or [min, max]"),
            (a, _, _) => { var (min, max) = a.SecondsRange("seconds"); return new Wait(null, min, max); });
        r.Add("Compare", Data, NodeArity.Leaf, Tr("Condition on a blackboard value (`global.` = world)."), "`key`, `op`: exists/missing/==/!=/</<=/>/>=, `value`",
            (a, _, _) =>
            {
                CompareOp op = ParseOp(a);
                return new Compare(null, a.Text("key"), op, op is CompareOp.Exists or CompareOp.Missing ? null : a.Value("value"));
            });
        r.Add("SetValue", Data, NodeArity.Leaf, Tr("Writes a value to the blackboard."), Tr("`key`, `value` (null removes it)"), (a, _, _) => new SetValue(null, a.Text("key"), a.Value("value")));
        r.Add("Log", Data, NodeArity.Leaf, Tr("An entry in the server log."), "`text`", (a, _, b) => new Log(null, a.Text("text"), b.Log));
        r.Add("Succeed", Data, NodeArity.Leaf, Tr("Immediate success."), "—", (_, _, _) => new ActionLeaf(null, _ => NodeStatus.Success));
        r.Add("Fail", Data, NodeArity.Leaf, Tr("Immediate failure."), "—", (_, _, _) => new ActionLeaf(null, _ => NodeStatus.Failure));
    }

    private static CompareOp ParseOp(NodeArgs a)
    {
        string text = a.Text("op", "exists");
        try { return Compare.Parse(text); }
        catch (FormatException error) { throw a.Error(error.Message); }
    }

    private static List<Consideration> Considerations(NodeArgs a, TreeBuilder builder)
    {
        var list = new List<Consideration>();
        if (a.Raw("considerations") is not { } raw) return list;
        if (raw.ValueKind != JsonValueKind.Array) throw a.Error(Tr("'considerations' must be an array."));
        foreach (JsonElement item in raw.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                string source = item.GetString()!;
                list.Add(new Consideration(source, builder.Registry.ResolveScore(source, a), ResponseCurve.Identity));
                continue;
            }
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("source", out JsonElement sourceElement) || sourceElement.ValueKind != JsonValueKind.String)
                throw a.Error(Tr("a consideration must be the text of a source or an object with the field 'source'."));
            string name = sourceElement.GetString()!;
            double Get(string key, double fallback) => item.TryGetProperty(key, out JsonElement v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : fallback;
            CurveKind kind = CurveKind.Linear;
            if (item.TryGetProperty("curve", out JsonElement curve) && (curve.ValueKind != JsonValueKind.String || !Enum.TryParse(curve.GetString(), true, out kind)))
                throw a.Error(Tr($"unknown curve {curve.GetRawText()} (linear, quadratic, inverse, logistic, step)."));
            foreach (JsonProperty property in item.EnumerateObject())
                if (property.Name is not ("source" or "curve" or "slope" or "exponent" or "offset" or "threshold"))
                    throw a.Error(Tr($"consideration '{name}': unknown field '{property.Name}'."));
            list.Add(new Consideration(name, builder.Registry.ResolveScore(name, a),
                new ResponseCurve(kind, Get("slope", 1), Get("exponent", 2), Get("offset", 0), Get("threshold", 0.5))));
        }
        return list;
    }
}
