namespace GothicRoleplay.BehaviorTree;

/// <summary>
/// The context of running the tree of one agent: its blackboard, that of the world, time, randomness and the owner (here
/// <see cref="Agents.NpcAgent"/>; the engine does not know it).
/// </summary>
public sealed class BtContext(Blackboard board, Blackboard global, Random random, object? owner = null)
{
    public Blackboard Board { get; } = board;
    public Blackboard Global { get; } = global;
    public Random Random { get; } = random;
    public object? Owner { get; } = owner;

    /// <summary>Time of the server session in the present tick of the tree.</summary>
    public TimeSpan Now { get; internal set; }
    /// <summary>Number of the tree tick (grows by 1 with every <see cref="BehaviorTree.Tick"/>).</summary>
    public long Frame { get; internal set; }
    /// <summary>The last leaf that ran (shown by the debugger when nothing in the tree is Running).</summary>
    public Node? LastLeaf { get; internal set; }

    /// <summary>Exceptions from nodes: the node ends with Failure and the error comes here (the log).</summary>
    public Action<Node, Exception>? Errors { get; set; }

    public T OwnerAs<T>() where T : class => Owner as T ?? throw new InvalidOperationException(Tr($"This node only works for an agent of type {typeof(T).Name}."));

    /// <summary>A value of the agent or (prefix "global.") of the world.</summary>
    public object? Read(string key) =>
        key.StartsWith("global.", StringComparison.OrdinalIgnoreCase) ? Global.Get(key[7..]) : Board.Get(key);

    public void Write(string key, object? value)
    {
        if (key.StartsWith("global.", StringComparison.OrdinalIgnoreCase)) Global.Set(key[7..], value);
        else Board.Set(key, value);
    }

    internal void Report(Node node, Exception error) => Errors?.Invoke(node, error);
}
