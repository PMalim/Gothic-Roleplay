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

/// <summary>Small books of items for the checks.</summary>
internal static class ItemBench
{
    /// <summary>One animation and one bonus, to put into a small book.</summary>
    public const string Table = """ "animations": { "a": { "start": [{ "ani": "S", "ms": 100 }], "loop": { "ani": "L", "ms": 500 }, "end": [{ "ani": "E", "ms": 200 }] } }, "bonuses": { "b": { "name": "B", "seconds": 5 } } """;

    public static ItemBook Book(string json) => ItemBook.Merge(new ItemBook(), JsonSerializer.Deserialize<ItemBook>(json, Json.Options)!);

    /// <summary>What is wrong with the book; null: nothing.</summary>
    public static string? Problem(string json)
    {
        try
        {
            Book(json).Check();
            return null;
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or NotSupportedException)
        {
            return error.Message;
        }
    }

    public static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
}
