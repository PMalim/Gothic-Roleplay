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

/// <summary>A character of a player.</summary>
internal static class PlayerChecks
{
    public static void Run(CheckThat Check)
    {
        Character(Check);
    }

    private static void Character(CheckThat Check)
    {
        var character = new PlayerCharacter("k", "Jan");
        Check("Player: not loaded yet", !character.IsLoaded);
        character.Restore(null);
        Check("Player: new one can be saved", character.IsLoaded);
        character.CountTime(TimeSpan.FromSeconds(1.6));
        character.CountTime(TimeSpan.FromSeconds(3.2));
        Check("Player: no time lost", character.PlaySeconds == 3);
        for (int i = 0; i <= PlayerCharacter.PeopleLimit; i++) character.Remember(new KnownPerson("p" + i, "x", "friend", ""), false);
        Check("Player: people limit", character.People.Count == PlayerCharacter.PeopleLimit);
        Check("Player: forget", character.Remember(new KnownPerson("p1", "", "", ""), true) && !character.People.ContainsKey("p1"));
    }
}
