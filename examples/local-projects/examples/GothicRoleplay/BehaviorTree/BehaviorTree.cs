using System.Text;

namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// The tree of one agent: root, context and diagnostics (the active path, a dump with the results of nodes like in the tree
/// view of the Unity editor).
/// </summary>
public sealed class BehaviorTree(string name, Node root, BtContext context)
{
    public string Name { get; } = name;
    public Node Root { get; } = root;
    public BtContext Context { get; } = context;
    public NodeStatus? LastStatus { get; private set; }

    public NodeStatus Tick(TimeSpan now)
    {
        Context.Now = now;
        Context.Frame++;
        return (LastStatus = Root.Tick(Context)).Value;
    }

    public void Abort() => Root.Abort(Context);

    public int Count => Walk(Root).Count();

    public static IEnumerable<Node> Walk(Node node)
    {
        yield return node;
        foreach (Node child in node.Children)
            foreach (Node inner in Walk(child)) yield return inner;
    }

    /// <summary>Nodes from the root to the running leaf (or to the last one run when nothing is running).</summary>
    public IReadOnlyList<Node> ActivePath
    {
        get
        {
            var path = new List<Node>();
            Node? node = Root;
            while (node is not null)
            {
                path.Add(node);
                node = node.Children.FirstOrDefault(child => child.IsRunning);
            }
            if (path[^1].Children.Count > 0 && Context.LastLeaf is { } leaf)
            {
                // Nothing is running: show the branch of the last leaf that ran.
                path.Clear();
                for (Node? n = leaf; n is not null; n = n.Parent) path.Insert(0, n);
            }
            return path;
        }
    }

    public Node? ActiveLeaf => ActivePath is { Count: > 0 } path && path[^1].Children.Count == 0 ? path[^1] : null;

    /// <summary>The path without the root and wrapping nodes, e.g. "life › meal › sits by the campfire".</summary>
    public string ActivePathText(int last = int.MaxValue)
    {
        var names = ActivePath.Skip(1).Where(node => node is not Decorator || node is UtilityOption).Select(node => node.Name).ToList();
        if (names.Count > last) names = ["…", .. names.TakeLast(last)];
        return string.Join(" › ", names);
    }

    /// <summary>
    /// A dump of the tree: [R] running, [+] success, [-] failure (results of the last tick), [ ] not visited in this tick.
    /// <paramref name="activeOnly"/> unfolds only the active branch (for the chat); other nodes take one line.
    /// </summary>
    public IReadOnlyList<string> Dump(bool activeOnly, int maxLines = 400)
    {
        var lines = new List<string>();
        HashSet<Node> active = [.. ActivePath];
        void Visit(Node node, int depth)
        {
            if (lines.Count >= maxLines) return;
            string mark = node.LastFrame == Context.Frame ? node.LastStatus switch
            {
                NodeStatus.Running => "[R]",
                NodeStatus.Success => "[+]",
                NodeStatus.Failure => "[-]",
                _ => "[ ]",
            } : "[ ]";
            var line = new StringBuilder();
            line.Append(new string(' ', depth * 2)).Append(mark).Append(' ').Append(node.Type.Length > 0 && node.Type != node.Name ? $"{node.Type}: {node.Name}" : node.Name);
            if (node.Describe() is { Length: > 0 } details) line.Append("  (").Append(details).Append(')');
            lines.Add(line.ToString());
            if (activeOnly && !active.Contains(node)) return;
            foreach (Node child in node.Children) Visit(child, depth + 1);
        }
        Visit(Root, 0);
        return lines;
    }
}
