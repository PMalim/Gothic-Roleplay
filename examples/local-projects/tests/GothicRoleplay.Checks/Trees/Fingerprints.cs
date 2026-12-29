using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Not a check: the shape of every resident's tree, to compare before and after a change of the engine.</summary>
internal static class Fingerprints
{
    public static void Write(string fingerprints, BehaviorContent content, NodeRegistry registry)
    {
        File.WriteAllLines(fingerprints, content.Khorinis.Residents.Select(resident =>
        {
            NpcSpec spec = ResidentFactory.Create(resident, content.Blocks);
            Node root = new TreeBuilder(registry, content.Trees).Build(CharacterTree.Compose(spec, content.Blocks), CharacterTree.Scope(spec, content.Blocks));
            return resident.Key + "\t" + string.Join(" ; ", root.Children.Select(child => child.Name + "=" + string.Join("|", BehaviorTree.Walk(child).Skip(1).Select(node => $"{node.Type}:{node.Name}:{node.Describe()}"))));
        }));
    }
}
