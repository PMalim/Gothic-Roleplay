using System.Text.Json;
using GothicRoleplay.Characters;
using GothicRoleplay.WorldData;

namespace GothicRoleplay.Agents;

/// <summary>Building behaviour trees.</summary>
public sealed partial class AgentDirector
{
    /// <summary>
    /// Builds (or rebuilds) the tree of an agent: its own from the editor (<see cref="NpcAgent.CustomRoot"/>) or from its
    /// behaviours; the old tree is aborted. An own tree that no longer builds (e.g. after a change of a subtree) gives way
    /// to the behaviours of the character.
    /// </summary>
    public void BuildTree(NpcAgent agent)
    {
        var scope = CharacterTree.Scope(agent.Spec, Content.Blocks);
        Node root;
        NodeDefinition definition;
        if (agent.CustomRoot is { } custom)
        {
            try { root = new TreeBuilder(Registry, Content.Trees, Log).Build(definition = custom, scope); }
            catch (TreeDefinitionException error)
            {
                Log($"[{agent.Name}] the own tree cannot be built ({error.Message}), so the character's behaviours are back.");
                agent.CustomRoot = null;
                agent.CustomLabel = null;
                root = new TreeBuilder(Registry, Content.Trees, Log).Build(definition = Compose(agent), scope);
            }
        }
        else root = new TreeBuilder(Registry, Content.Trees, Log).Build(definition = Compose(agent), scope);
        agent.RootDefinition = definition;
        var context = new BtContext(agent.Board, Global, agent.Random, agent)
        {
            Errors = (node, error) => Log($"[{agent.Name}] node {node}: {error.GetType().Name}: {error.Message}"),
        };
        try { agent.Tree?.Abort(); } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { }
        agent.Tree = new BehaviorTree.BehaviorTree(agent.Name, root, context);
    }

    public NodeDefinition Compose(NpcAgent agent) => CharacterTree.Compose(agent.Spec, Content.Blocks);

    /// <summary>
    /// Builds a definition as the agent would (with its $parameters); returns an error instead of throwing (the editor's
    /// "Check").
    /// </summary>
    public Node? TryBuild(NodeDefinition definition, NpcAgent? agent, out TreeDefinitionException? error)
    {
        error = null;
        IReadOnlyDictionary<string, JsonElement>? scope = agent is null ? null : CharacterTree.Scope(agent.Spec, Content.Blocks);
        try { return new TreeBuilder(Registry, Content.Trees, Log).Build(definition, scope); }
        catch (TreeDefinitionException failure) { error = failure; return null; }
    }

    /// <summary>
    /// Gives an agent its own tree (null: from its behaviours) and starts it at once. Checks first that it builds.
    /// </summary>
    public TreeDefinitionException? SetCustomRoot(NpcAgent agent, NodeDefinition? root, string? label)
    {
        if (root is not null && TryBuild(root, agent, out TreeDefinitionException? error) is null) return error;
        agent.CustomRoot = root;
        agent.CustomLabel = root is null ? null : label;
        if (agent.IsAlive) BuildTree(agent);
        agent.Wake = true;
        return null;
    }

    /// <summary>
    /// Builds every block and every list of behaviours on trial before the game takes new content: a typo must not stop a
    /// living world.
    /// </summary>
    public static int Validate(BehaviorContent content, NodeRegistry registry)
    {
        int nodes = 0;
        var builder = new TreeBuilder(registry, content.Trees);
        var checkedLists = new HashSet<string>(StringComparer.Ordinal);
        IEnumerable<Resident> blocks = content.Blocks.Blocks.Keys.Select(id => new Resident
        {
            Name = Tr($"{BlockBook.FileName}, '{id}'"),
            Instance = "PC_HERO",
            Profession = content.Blocks.Professions.Keys.FirstOrDefault(""),
            Day = [new ResidentTask(0, 0, [], "", 0, 0, 0, 0)],
            Behaviors = [new CharacterBehavior { Block = id }],
        });
        foreach (Resident resident in blocks.Concat(content.Khorinis.Residents))
        {
            // Most residents share the same few lists and the same work.
            if (!checkedLists.Add(JsonSerializer.Serialize(new { resident.Behaviors, resident.Profession, Steps = resident.Day.Select(task => task.Steps) })))
            {
                continue;
            }

            NpcSpec spec = ResidentFactory.Create(resident, content.Blocks);
            try
            {
                nodes += BehaviorTree.BehaviorTree.Walk(builder.Build(CharacterTree.Compose(spec, content.Blocks), CharacterTree.Scope(spec, content.Blocks))).Count();
            }
            catch (TreeDefinitionException error)
            {
                string reason = resident.Profession.Length > 0 || resident.IsBeast ? "" : Tr("the character has no profession, and its lines come from there. ");
                throw new TreeDefinitionException(resident.Name, reason + error.Message, error);
            }
        }

        return nodes;
    }
}
