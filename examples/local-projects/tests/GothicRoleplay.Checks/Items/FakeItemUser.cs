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

/// <summary>Writes down what the effects of items do.</summary>
internal sealed class FakeItemUser : IItemUser
{
    public List<string> Log { get; } = [];
    public int MaxHealth => 100;
    public int MaxMana => 20;
    public int MaxStamina => 200;
    public void ChangeHealth(int amount) => Log.Add($"hp{amount}");
    public void ChangeMana(int amount) => Log.Add($"mp{amount}");
    public void ChangeStamina(int amount) => Log.Add($"st{amount}");
    public void Raise(PlayerAttribute attribute, int amount) => Log.Add($"{attribute}{amount}");
    public void AddBonus(string key, BonusDefinition bonus, string item, double seconds) => Log.Add($"{key}{seconds}");
    public void EndBonus(string? key) => Log.Add($"cure{key}");
    public void Give(string item, int amount) => Log.Add($"{item}{amount}");
    public void Learn(IReadOnlyList<string> recipes) => Log.Add(string.Join('+', recipes));
    public void Notice(string text) => Log.Add(text);
    public void ShowVisual(string effect, double seconds) => Log.Add($"{effect}{seconds}");
    public void PlaySound(string sound) => Log.Add(sound);
}
