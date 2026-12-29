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

/// <summary>Leaf that stays Running and counts OnEnter / OnAbort.</summary>
internal sealed class Probe(string name) : Node(name)
{
    public int Entered { get; private set; }
    public int Aborted { get; private set; }
    protected override void OnEnter(BtContext context) => Entered++;
    protected override NodeStatus Execute(BtContext context) => NodeStatus.Running;
    protected override void OnAbort(BtContext context) => Aborted++;
}
