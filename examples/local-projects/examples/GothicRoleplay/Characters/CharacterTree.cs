using System.Text.Json;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Characters.Own;

namespace GothicRoleplay.Characters;

/// <summary>Puts the tree of a character together from its list of behaviours.</summary>
public static class CharacterTree
{
    /// <summary>A Selector with the LowerPriority abort: the higher on the list, the more important.</summary>
    public static NodeDefinition Compose(NpcSpec spec, BlockBook blocks)
    {
        NodeDefinition[] children = [.. spec.Resident.Behaviors.Select(behavior => Node(behavior, blocks))];
        if (children.Length == 0)
        {
            children = [NodeDefinition.Create("Wait", Tr("stands"), new { seconds = 5 })];
        }

        return NodeDefinition.Create("Selector", spec.Name, new { abort = "LowerPriority" }, children);
    }

    public static string NameOf(CharacterBehavior behavior, BlockBook blocks) =>
        behavior.Name ?? (behavior.Block is { } id ? blocks.Find(id)?.Name : null) ?? behavior.Tree ?? Tr("own");

    /// <summary>Parameters seen in the whole tree: who the character is, what its behaviours give and what its profession says.</summary>
    public static Dictionary<string, JsonElement> Scope(NpcSpec spec, BlockBook blocks)
    {
        var scope = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = JsonSerializer.SerializeToElement(spec.Name),
            ["label"] = JsonSerializer.SerializeToElement(spec.Label),
            ["faction"] = JsonSerializer.SerializeToElement(spec.Faction),
            ["reach"] = JsonSerializer.SerializeToElement(spec.AttackRange),
            [TreeBuilder.RoutineParameter] = JsonSerializer.SerializeToElement(DayTree.Build(spec.Resident)),
        };
        foreach ((string name, JsonElement value) in spec.Resident.Behaviors.SelectMany(behavior => ParametersOf(behavior, blocks)))
        {
            scope.TryAdd(name, value);
        }

        foreach ((string name, JsonElement value) in blocks.Professions.GetValueOrDefault(spec.Resident.Profession)?.With ?? [])
        {
            scope.TryAdd(name, value);
        }

        return scope;
    }

    /// <summary>
    /// Parameters a tree asks for, together with the trees it inserts. Without $name, $label, $faction and $reach: every
    /// character knows those.
    /// </summary>
    public static IReadOnlyList<string> ParametersIn(TreeLibrary trees, string tree)
    {
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        Collect(trees, tree, [], found);
        found.ExceptWith(["name", "label", "faction", "reach"]);
        return [.. found];
    }

    private static void Collect(TreeLibrary trees, string tree, HashSet<string> given, SortedSet<string> found)
    {
        if (trees.Find(tree) is { } root)
        {
            CollectNode(trees, root, given, found);
        }
    }

    private static void CollectNode(TreeLibrary trees, NodeDefinition node, HashSet<string> given, SortedSet<string> found)
    {
        IEnumerable<JsonElement> values = node.Args.Values;
        if (node.Type.Equals("Use", StringComparison.OrdinalIgnoreCase) && node.Args.TryGetValue("with", out JsonElement with) && with.ValueKind == JsonValueKind.Object)
        {
            values = values.Concat(with.EnumerateObject().Select(field => field.Value));
        }

        found.UnionWith(values.Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()!)
            .Where(text => text.StartsWith('$')).Select(text => text[1..]).Where(name => !given.Contains(name)));

        if (node.Type.Equals("Use", StringComparison.OrdinalIgnoreCase) && node.Args.TryGetValue("tree", out JsonElement next) && next.ValueKind == JsonValueKind.String)
        {
            HashSet<string> inner = new(given, StringComparer.OrdinalIgnoreCase);
            if (node.Args.TryGetValue("with", out JsonElement passed) && passed.ValueKind == JsonValueKind.Object)
            {
                inner.UnionWith(passed.EnumerateObject().Select(field => field.Name));
            }

            Collect(trees, next.GetString()!, inner, found);
        }

        foreach (NodeDefinition child in node.Children)
        {
            CollectNode(trees, child, given, found);
        }
    }

    private static NodeDefinition Node(CharacterBehavior behavior, BlockBook blocks)
    {
        BehaviorBody body = behavior.Block is { } id
            ? blocks.Find(id) ?? throw new TreeDefinitionException(BlockBook.FileName, Tr($"there is no block '{id}'."))
            : behavior;
        string name = NameOf(behavior, blocks);
        if (body.HasSteps)
        {
            return OwnBehaviorTree.Build(name, body);
        }

        var args = new Dictionary<string, object?> { ["tree"] = body.Tree };
        if (ParametersOf(behavior, blocks) is { Count: > 0 } with)
        {
            args["with"] = with;
        }

        return NodeDefinition.Create("Use", name, args);
    }

    private static Dictionary<string, JsonElement> ParametersOf(CharacterBehavior behavior, BlockBook blocks)
    {
        var with = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (Dictionary<string, JsonElement>? source in new[] { behavior.Block is { } id ? blocks.Find(id)?.With : null, behavior.With })
        {
            foreach ((string name, JsonElement value) in source ?? [])
            {
                with[name] = value;
            }
        }

        return with;
    }
}
