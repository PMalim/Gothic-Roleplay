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
using static ItemBench;

/// <summary>The timeline of one use, and effects reaching the player.</summary>
internal static class ItemUseChecks
{
    public static void Run(CheckThat Check)
    {
        CheckTimeline(Check);
        CheckEffects(Check);
    }

    private static void CheckTimeline(CheckThat Check)
    {
        ItemBook book = Book($$"""{ {{Table}}, "items": { "X": { "animation": "a" }, "LONG": { "animation": "a", "seconds": 10, "reusable": true } } }""");
        ItemUse Use(string id) => new(id, book.Items[id], book.AnimationOf(book.Items[id]), At(0));
        ItemUse use = Use("X");
        Check("Use: starts at once", use.Advance(At(0)).SequenceEqual(["S"]) && use.Advance(At(0.05)).Count == 0);
        Check("Use: a slow tick skips nothing", use.Advance(At(0.65)).SequenceEqual(["L", "E"]));
        Check("Use: done after the last step", !use.IsDone(At(0.79)) && use.IsDone(At(0.8)));
        ItemUse play = Use("LONG");
        play.Advance(At(0));
        Check("Use: work starts after taking out", play.WorkFrom == At(0.1));
        Check("Use: own length", !play.IsDone(At(10.2)) && play.IsDone(At(10.3)));
        Check("Use: cannot stop while taking out", !play.Abandon(At(0.05)) && !play.IsAbandoned);
        play.Advance(At(3));
        Check("Use: stops early", play.Abandon(At(3)) && play.IsAbandoned && play.Advance(At(3)).SequenceEqual(["E"]) && play.IsDone(At(3.2)));
        Check("Use: stops once", !play.Abandon(At(3.1)));
        var posed = new ItemUse("LONG", book.Items["LONG"], book.AnimationOf(book.Items["LONG"]).Posed(), At(0));
        Check("Use: the game plays the work", posed.Advance(At(5)).Count == 0 && posed.Hand == ItemHand.None && posed.WorkFrom == At(0) && posed.IsDone(At(10)));
        Check("Use: without an animation", new ItemUse("X", new ItemDefinition(), book.AnimationOf(new ItemDefinition()), At(5)).IsDone(At(5)));
    }

    private static void CheckEffects(CheckThat Check)
    {
        ItemBook all = Book("""
            { "animations": { "a": {} }, "stations": { "s": { "name": "S", "schemes": ["S"], "animation": "a" } },
              "recipes": { "r": { "name": "R", "station": "s", "item": "X", "needs": { "Y": 1 } } },
              "bonuses": { "b": { "name": "B", "seconds": 5 } }, "items": { "X": { "effects": [
              { "type": "health", "amount": 5, "percent": 10 }, { "type": "mana", "percent": -100 }, { "type": "raise", "attribute": "strength", "amount": 2 },
              { "type": "bonus", "bonus": "b", "seconds": 7 }, { "type": "cure" }, { "type": "give", "item": "ITMI_GOLD", "amount": 3 },
              { "type": "recipe", "recipes": ["r"] }, { "type": "message", "text": "hej" }, { "type": "visual", "effect": "FX" }, { "type": "sound", "sound": "S" } ] } } }
            """);
        all.Check();
        var drinker = new FakeItemUser();
        foreach (ItemEffect effect in all.Items["x"].Effects) effect.Apply(drinker, "X", all);
        Check("Effects: applied", string.Join(" ", drinker.Log) == "hp15 mp-20 Strength2 b7 cure ITMI_GOLD3 r hej FX3 S", string.Join(" ", drinker.Log));
    }
}
