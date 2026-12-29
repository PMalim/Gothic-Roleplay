namespace GothicRoleplay.BehaviorTree;

public enum NodeStatus { Success, Failure, Running }

/// <summary>
/// A node of a behaviour tree, with the life cycle of Unity tasks: <see cref="OnEnter"/> on entering a node that was not
/// running, <see cref="Execute"/> every tick, <see cref="OnExit"/> after Success / Failure, <see cref="OnAbort"/> when the
/// branch lost its priority. Every agent has its own instance of the tree, so nodes keep their state in fields.
/// </summary>
public abstract class Node
{
    protected Node(string? name) => Name = string.IsNullOrWhiteSpace(name) ? GetType().Name : name;

    /// <summary>Name seen in the debugger (/bt) and in the path of the active branch.</summary>
    public string Name { get; set; }
    /// <summary>Type from the node registry (e.g. "Sequence", "MoveTo"); set when built from JSON.</summary>
    public string Type { get; set; } = "";
    /// <summary>
    /// The JSON definitions the node comes from: its own and the "Use" nodes that inserted it (the CEF editor maps live
    /// nodes to its own by them, to highlight what runs).
    /// </summary>
    public List<GothicRoleplay.Definitions.NodeDefinition> Sources { get; } = [];
    public Node? Parent { get; private set; }
    public virtual IReadOnlyList<Node> Children => [];

    /// <summary>
    /// Result of the last tick and the number of the tree frame it fell in (the debugger marks nodes of the present frame).
    /// </summary>
    public NodeStatus? LastStatus { get; private set; }
    public long LastFrame { get; private set; } = -1;
    public bool IsRunning { get; private set; }

    /// <summary>
    /// A condition node (without side effects): the "Self" aborts of a sequence check it again every tick, also when the
    /// sequence is further on.
    /// </summary>
    public virtual bool IsConditional => false;

    public NodeStatus Tick(BtContext context)
    {
        if (!IsRunning) OnEnter(context);
        NodeStatus status;
        try { status = Execute(context); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            context.Report(this, error);
            status = NodeStatus.Failure;
        }
        LastStatus = status;
        LastFrame = context.Frame;
        IsRunning = status == NodeStatus.Running;
        if (Children.Count == 0) context.LastLeaf = this;
        if (!IsRunning) OnExit(context, status);
        return status;
    }

    /// <summary>The branch lost its priority or the agent is being reset: stop what this subtree does.</summary>
    public void Abort(BtContext context)
    {
        if (!IsRunning) return;
        IsRunning = false;
        foreach (Node child in Children) child.Abort(context);
        OnAbort(context);
    }

    protected virtual void OnEnter(BtContext context) { }
    protected abstract NodeStatus Execute(BtContext context);
    protected virtual void OnExit(BtContext context, NodeStatus status) { }
    protected virtual void OnAbort(BtContext context) { }

    /// <summary>A short description of the parameters in the debugger, e.g. "hunger &gt; 0.6".</summary>
    public virtual string Describe() => "";

    protected T Adopt<T>(T child) where T : Node
    {
        if (child.Parent is not null) throw new InvalidOperationException(Tr($"Node '{child.Name}' already has the parent '{child.Parent.Name}'."));
        child.Parent = this;
        return child;
    }

    public override string ToString() => Type.Length > 0 && Type != Name ? $"{Type} \"{Name}\"" : Name;
}
