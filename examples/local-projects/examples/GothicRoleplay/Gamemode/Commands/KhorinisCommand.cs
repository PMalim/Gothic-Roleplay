using GothicOnline.Commands;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Mapping Khorinis from the game files and an overview of groups: /khorinis.</summary>
public sealed partial class Gamemode
{
    private const string ServerDataFile = "data.xml";
    private const string GothicDirectoryVariable = "GOTHIC_DIRECTORY";

    private static readonly string[] GothicDirectories =
    [
        @"C:\Program Files (x86)\Steam\steamapps\common\Gothic II",
        @"C:\Program Files\Steam\steamapps\common\Gothic II",
        @"C:\GOG Games\Gothic 2 Gold",
        @"C:\Gothic II",
    ];

    private bool isMapping;

    [Command("khorinis", Permission = Accounts.AdminList.Permission, Description = "groups on the map; /khorinis map [Gothic folder] reads the whole island from the game files, /khorinis go <group> takes you there")]
    private string Khorinis(Player caller, string action = "groups", [Rest] string? value = null) => action.ToLowerInvariant() switch
    {
        "map" => MapKhorinis(value),
        "go" or "go" => GoToGroup(caller, value ?? ""),
        _ => ListGroups(caller),
    };

    private string MapKhorinis(string? directory)
    {
        if (isMapping)
        {
            return Tr("The mapping is already running.");
        }

        if (FindGothic(directory) is not { } gothic)
        {
            return Tr("I do not know the Gothic folder. Give it: /khorinis map C:\\Games\\Gothic II");
        }

        isMapping = true;
        GroupRules rules = director.Content.Groups;
        string[] targets = [.. GothicRoleplay.Editor.EditorService.ContentDirectoriesOf(contentDirectory)];
        server.Run(async () =>
        {
            string result;
            try
            {
                MappingResult mapped = await Task.Run(() => KhorinisMapper.Map(gothic, ServerDataFile, rules));
                foreach (string target in targets)
                {
                    mapped.Map.Save(target);
                    mapped.Stations.Save(target);
                    mapped.Chests.Save(target);
                }

                foreach (string skipped in mapped.Skipped)
                {
                    server.Log($"Khorinis: skipped {skipped}");
                }

                result = Tr($"Khorinis mapped: {mapped.Map.Residents.Count} characters, {mapped.Stations.Stations.Count} stations, {mapped.Waypoints} waypoints, ")
                    + Tr($"{mapped.Freepoints} freepoints, {mapped.Skipped.Count} skipped. The characters will appear in a moment.");
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Xml.XmlException)
            {
                result = Tr($"The mapping failed: {error.Message}");
            }
            finally
            {
                isMapping = false;
            }

            Announce(result);
        });

        return Tr($"Reading the game files from {gothic}...");
    }

    private static string? FindGothic(string? directory)
    {
        directory ??= Environment.GetEnvironmentVariable(GothicDirectoryVariable) ?? GothicDirectories.FirstOrDefault(Directory.Exists);
        return Directory.Exists(directory) ? directory : null;
    }

    private void Announce(string text)
    {
        server.Log(text);
        foreach (Player player in server.Players)
        {
            player.SendMessage(Texts.Info, text);
        }
    }

    private string ListGroups(Player caller)
    {
        foreach ((string id, CommunityDef community) in director.Content.Settings.Communities)
        {
            NpcAgent[] members = MembersOf(id);
            int fallen = members.Count(agent => director.Fallen.Contains(agent.Key));
            string attitude = AttitudeText(director.StandingIn(id, caller.Name).Attitude);
            caller.SendMessage(
                Texts.Info,
                $"{id}: {community.Label}, {members.Length} os.{(fallen > 0 ? $" (zabitych {fallen})" : "")}, stosunek: {attitude}");
        }

        return Tr("Go there: /khorinis go <group>, e.g. /khorinis go akil");
    }

    private string GoToGroup(Player caller, string id)
    {
        // The most crowded spot: the member with the most friends around.
        NpcAgent[] members = [.. MembersOf(id).Where(agent => agent.IsAlive)];
        NpcAgent? center = members.MaxBy(agent => members.Count(other => other.Position.DistanceTo(agent.Position).Centimeters < 2000));
        if (center is null)
        {
            return Tr($"Groups: {string.Join(", ", director.Content.Settings.Communities.Keys)}");
        }

        Position at = center.Position;
        caller.Position = new Position(at.X + 150, at.Y + 100, at.Z);
        return Tr($"{director.Content.Settings.Communities[director.CommunityOf(center.Faction)].Label}: {members.Length} alive.");
    }

    private NpcAgent[] MembersOf(string community) =>
        [.. director.Agents.Where(agent => director.CommunityOf(agent.Faction).Equals(community, StringComparison.OrdinalIgnoreCase))];
}
