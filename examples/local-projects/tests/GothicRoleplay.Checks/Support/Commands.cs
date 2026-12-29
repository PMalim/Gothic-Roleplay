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

/// <summary>Not checks: work on the content from the files of the game, started with arguments.</summary>
internal static class Commands
{
    /// <returns>False when the arguments are not a command.</returns>
    public static bool TryRun(string[] args)
    {
        switch (args)
        {
            case ["map", var gothic, var dataFile, var target]:
                MapKhorinis(gothic, dataFile, target);
                return true;

            case ["find", var gothic, var item]:
                FindItem(gothic, item);
                return true;

            case ["chests", var gothic, var target]:
                WriteChests(gothic, target);
                return true;

            case ["items", var gothic, var target]:
                ReadItems(gothic, target);
                return true;

            case ["items", var gothic]:
                RefreshPrices(gothic);
                return true;

            case ["relief", var gothic, var target]:
                GothicRoleplay.WorldData.Relief.ReliefMaker.Make(KhorinisMapper.ReadWorld(gothic), target, 100);
                return true;

            case ["ways", var gothic, var target]:
                Console.WriteLine($"Waypoints: {WayNetFile.Write(gothic, target)} written to {target}");
                return true;

            case ["docs"]:
                GeneratedFiles.Write();
                return true;

            default:
                return false;
        }
    }

    /// <summary>Writes khorinis.json, like /khorinis map does.</summary>
    private static void MapKhorinis(string gothic, string dataFile, string target)
    {
        GroupRules rules = JsonSerializer.Deserialize<GroupRules>(File.ReadAllText(Path.Combine(target, GroupRules.FileName)), Json.Options)!;
        MappingResult mapped = KhorinisMapper.Map(gothic, dataFile, rules);
        mapped.Map.Save(target);
        Console.WriteLine($"{mapped.Map.Residents.Count} residents, {mapped.Map.Items.Count} items, skipped {mapped.Skipped.Count}");
        foreach (string skipped in mapped.Skipped)
        {
            Console.WriteLine("  " + skipped);
        }

        foreach (var group in mapped.Map.Residents.GroupBy(resident => resident.Faction))
        {
            Console.WriteLine($"  {group.Key} {group.Count()}");
        }
    }

    /// <summary>Where the game itself puts an item, for the "fields" of missions.json.</summary>
    private static void FindItem(string gothic, string item)
    {
        foreach (WorldPoint spot in ZenWorld.ItemsIn(KhorinisMapper.ReadWorld(gothic), item))
        {
            Console.WriteLine(FormattableString.Invariant($"[{spot.X:0}, {spot.Y:0}, {spot.Z:0}],"));
        }
    }

    /// <summary>Writes only gothic-chests.json, like /khorinis map.</summary>
    private static void WriteChests(string gothic, string target)
    {
        var map = new GothicRoleplay.Life.ChestMap { Chests = ZenWorld.Read(KhorinisMapper.ReadWorld(gothic)).Chests };
        map.Save(target);
        Console.WriteLine($"{map.Chests.Count} chests, locked: {map.Chests.Count(chest => chest.Pins > 0)}");
    }

    /// <summary>Writes gothic-items.json and gothic-stations.json, like /items map and /khorinis map.</summary>
    private static void ReadItems(string gothic, string target)
    {
        ItemBook read = GothicItemReader.Read(gothic);
        read.Save(target);
        var world = new StationMap { Stations = ZenWorld.Read(KhorinisMapper.ReadWorld(gothic)).Stations };
        world.Save(target);
        Console.WriteLine($"stations: {string.Join(", ", world.Stations.CountBy(station => station.Scheme).Select(scheme => $"{scheme.Key} {scheme.Value}"))}");
        Console.WriteLine($"{read.Items.Count} items, without effects: {string.Join(", ", read.Items.Where(item => item.Value.Effects.Count == 0).Select(item => item.Key))}");
    }

    /// <summary>Reads only the items of khorinis.json again, without moving anybody.</summary>
    private static void RefreshPrices(string gothic)
    {
        KhorinisMap map = KhorinisMap.Load(GothicRoleplay.Storage.ContentSet.FromDirectory(CheckPaths.Content));
        map.Items.Clear();
        foreach ((string item, ItemInfo info) in KhorinisMapper.ReadItems(gothic))
        {
            map.Items[item] = info;
        }

        map.Save(CheckPaths.Content);
        Console.WriteLine($"{map.Items.Count} items");
    }
}
