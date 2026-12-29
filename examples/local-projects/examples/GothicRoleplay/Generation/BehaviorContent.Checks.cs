using System.Text.Json;
using GothicRoleplay.Characters;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Generation;

/// <summary>Mistakes that would only show in the game: unknown names, leaders and behaviours.</summary>
public sealed partial class BehaviorContent
{
    private static void CheckCommunities(Settings settings)
    {
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string id, Relations.CommunityDef community) in settings.Communities)
        {
            if (community.Factions.Count == 0 && settings.Factions.ContainsKey(id))
            {
                community.Factions.Add(id);
            }

            foreach (string faction in community.Factions)
            {
                if (!settings.Factions.ContainsKey(faction))
                {
                    throw new InvalidDataException(Tr($"settings.json, communities.{id}: there is no faction '{faction}'."));
                }

                if (!owners.TryAdd(faction, id))
                {
                    throw new InvalidDataException(Tr($"settings.json, communities: the faction '{faction}' is in '{owners[faction]}' and '{id}'."));
                }
            }

            foreach (string ally in community.Allies.Keys)
            {
                if (!settings.Communities.ContainsKey(ally))
                {
                    throw new InvalidDataException(Tr($"settings.json, communities.{id}: there is no ally '{ally}'."));
                }
            }
        }
    }

    private static void CheckLeaders(Settings settings, Rules.RuleCatalog catalog, WorldData.KhorinisMap map)
    {
        foreach ((string id, Relations.CommunityDef community) in settings.Communities)
        {
            if (community.Leader.Length == 0)
            {
                continue;
            }

            Named($"settings.json, communities.{id}", () => catalog.DemandNpc(community.Leader));
            WorldData.Resident leader = map.Residents.First(resident => Rules.NpcKey.Matches(resident.Key, community.Leader));
            if (!community.Factions.Contains(leader.Faction, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(Tr($"settings.json, communities.{id}: the leader '{community.Leader}' does not live there."));
            }
        }
    }

    private static void CheckResidents(WorldData.KhorinisMap map, WorldData.GroupRules rules, Settings settings, BlockBook blocks)
    {
        IEnumerable<(string File, string Faction, string Profession)> uses =
            rules.Groups.Select(rule => (WorldData.GroupRules.FileName, rule.Faction, rule.Profession))
                .Concat(map.Residents.Select(resident => (WorldData.KhorinisMap.FileName, resident.Faction, resident.Profession)));

        foreach ((string file, string faction, string profession) in uses.Distinct())
        {
            if (!settings.Factions.ContainsKey(faction))
            {
                throw new InvalidDataException(Tr($"{file}: there is no faction '{faction}' in settings.json."));
            }

            if (profession.Length > 0 && !blocks.Professions.ContainsKey(profession))
            {
                throw new InvalidDataException(Tr($"{file}: there is no profession '{profession}' in blocks.json, professions."));
            }
        }
    }

    private static void CheckBehaviors(BehaviorCheck check, WorldData.KhorinisMap map)
    {
        check.DemandBlocks();
        foreach (WorldData.Resident resident in map.Residents)
        {
            check.DemandList($"{resident.Name} ({resident.Key})", resident.Behaviors);
        }
    }

    /// <summary>Items from the price list, from items.json and what residents wear. Empty until the world is mapped.</summary>
    private static HashSet<string> ItemsOf(WorldData.KhorinisMap map, Items.ItemBook book)
    {
        var known = new HashSet<string>(map.Items.Keys, StringComparer.OrdinalIgnoreCase);
        if (known.Count > 0)
        {
            known.UnionWith(book.Items.Keys);
            known.UnionWith(map.Residents.Where(resident => !resident.IsCustom).SelectMany(resident => new[] { resident.Melee, resident.Armor }).OfType<string>());
        }

        return known;
    }

    private static void Named(string file, Action check)
    {
        try
        {
            check();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"{file}: {error.Message}", error);
        }
    }
}
