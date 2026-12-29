using System.Text.Json.Serialization;
using GothicRoleplay.Characters;
using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Rules;

namespace GothicRoleplay.Areas;

/// <summary>behaviors/areas.json: land drawn on the map of the panel.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AreaBook
{
    public const string FileName = "areas.json";

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public Dictionary<string, Area> Areas { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>All visits of beasts with the area they come to.</summary>
    [JsonIgnore]
    public IEnumerable<(string Id, BeastVisit Visit, Area Area)> Visits =>
        Areas.Values.SelectMany(area => area.Beasts.Select(visit => (visit.Key, visit.Value, area)));

    public BeastVisit? FindVisit(string id) => Visits.FirstOrDefault(visit => visit.Id.Equals(id, StringComparison.OrdinalIgnoreCase)).Visit;

    /// <summary>Own one or of the nearest area around it; empty: nobody's.</summary>
    public string CommunityOf(Area area)
    {
        Area? current = area;
        while (current is { Community.Length: 0, Inside.Length: > 0 })
        {
            current = Areas.GetValueOrDefault(current.Inside);
        }

        return current?.Community ?? "";
    }

    /// <summary>Outlines of whole farms and towns.</summary>
    public IEnumerable<Area> BordersOf(string community) => Areas.Values.Where(area =>
        area.Inside.Length == 0 && area.Community.Equals(community, StringComparison.OrdinalIgnoreCase));

    /// <summary>Fields learn the outline of the land they lie on.</summary>
    public void Link(MissionBook missions)
    {
        foreach ((string id, ItemField field) in missions.Fields)
        {
            field.Land = Areas.GetValueOrDefault(field.Area);
            if (field.Area.Length > 0 && field.Land is null)
            {
                throw new InvalidDataException(Tr($"{MissionBook.FileName}, field '{id}': there is no area '{field.Area}'."));
            }
        }
    }

    public void Check(RuleCatalog catalog, BlockBook blocks)
    {
        var visits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string id, Area area) in Areas)
        {
            LifeCheck.Within($"areas.{id}", () =>
            {
                area.Check(catalog, blocks);
                LifeCheck.Demand(area.Inside.Length == 0 || Areas.ContainsKey(area.Inside), Tr($"there is no area '{area.Inside}'"));
                LifeCheck.Demand(!IsInsideItself(id), Tr("an area cannot lie in itself"));
                foreach (string visit in area.Beasts.Keys)
                {
                    LifeCheck.Demand(visits.Add(visit), Tr($"another visit of beasts already has the id '{visit}'"));
                }
            });
        }
    }

    private bool IsInsideItself(string id)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string current = id;
        while (current.Length > 0 && Areas.TryGetValue(current, out Area? area))
        {
            if (!seen.Add(current))
            {
                return true;
            }

            current = area.Inside;
        }

        return false;
    }
}
