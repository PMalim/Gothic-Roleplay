using GothicRoleplay.Missions;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>
/// Things hidden for a mission. The server tells only the player with that mission about them, together with the places
/// used with the left Ctrl, so nobody else sees them or can take them.
/// </summary>
public sealed partial class Gamemode
{
    private static readonly AnimationName PickUp = new("T_PLUNDER");

    /// <summary>The hidden things each player was told about last.</summary>
    private readonly Dictionary<PlayerId, string[]> shownFinds = [];

    /// <param name="Id">The mission and the number of the thing in it.</param>
    private sealed record HiddenThing(string Id, string Mission, int Index, MissionDefinition Definition, MissionFind Find);

    private void StartFinds()
    {
        server.Events.PlayerDisconnected.Subscribe(e => shownFinds.Remove(e.Player.Id));
        StartFindGuards();
    }

    /// <summary>What still lies in the world for this player.</summary>
    private IEnumerable<HiddenThing> FindsFor(Player player) => TryCharacter(player, out PlayerCharacter? character)
        ? FindsOf(character).Where(hidden => character.Memory.Recall(MissionGoals.FoundFact(hidden.Mission, hidden.Index)) == 0)
        : [];

    /// <summary>All of the missions in progress, the found ones too.</summary>
    private IEnumerable<HiddenThing> FindsOf(PlayerCharacter character) => ActiveMissions(character)
        .SelectMany(active => active.Mission.Finds.Select((find, index) => new HiddenThing($"{active.Id}:{index}", active.Id, index, active.Mission, find)));

    /// <summary>Tells the player about the places again, but only when something appeared or disappeared.</summary>
    private void ShowFinds(Player player)
    {
        IEnumerable<string> now = FindsFor(player).Select(hidden => hidden.Id);
        if (!now.SequenceEqual(shownFinds.GetValueOrDefault(player.Id) ?? []))
        {
            SendPlaces(player);
        }
    }

    private void TakeFind(Player player, string id)
    {
        if (FindsFor(player).FirstOrDefault(hidden => hidden.Id == id) is not { } hidden
            || !TryCharacter(player, out PlayerCharacter? character)
            || !IsAt(player, hidden.Find.Position, hidden.Find.Reach))
        {
            return;
        }

        if (player.WeaponMode != WeaponMode.None)
        {
            Notify(player, Tr("Put your weapon away first."));
            return;
        }

        using var _ = causes.Begin("mission", hidden.Mission);
        character.Memory.Remember(MissionGoals.FoundFact(hidden.Mission, hidden.Index), 1, DateTimeOffset.UtcNow);
        player.PlayAnimation(PickUp);
        GiveItem(player, hidden.Find.Item, 1);
        MissionGoal goal = MissionGoals.Of(hidden.Mission, hidden.Definition, new GoalView(this, player, character), TitleOf)
            .First(goal => goal.Item.Equals(hidden.Find.Item, StringComparison.OrdinalIgnoreCase));
        ShowProgress(player, hidden.Mission, hidden.Definition, goal.Name, goal.Have, goal.Need);
        MissionsChanged(player, character);
    }
}
