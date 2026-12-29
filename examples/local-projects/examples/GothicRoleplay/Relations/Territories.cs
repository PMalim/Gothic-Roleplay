using GothicRoleplay.Areas;

namespace GothicRoleplay.Relations;

/// <summary>Whose land it is. Plain logic, without the server.</summary>
public static class Territories
{
    /// <summary>Somebody walking along the edge does not leave and enter again and again (cm).</summary>
    public const float EdgeMargin = 500;

    /// <summary>The community whose land this is; empty: nobody's. A small camp wins with the town around it.</summary>
    /// <param name="current">The community the player was in a moment ago.</param>
    /// <param name="areas">Borders drawn in the panel. A community that has one no longer uses its circles.</param>
    public static string Find(IReadOnlyDictionary<string, CommunityDef> communities, Position place, string current = "", AreaBook? areas = null)
    {
        string owner = "";
        double smallest = double.MaxValue;
        foreach ((string id, CommunityDef community) in communities)
        {
            float margin = id == current ? EdgeMargin : 0;
            if (SizeAt(community, [.. areas?.BordersOf(id) ?? []], place, margin) is { } size && size < smallest)
            {
                owner = id;
                smallest = size;
            }
        }

        return owner;
    }

    /// <summary>Surface of the smallest piece of this community's land here; null: this is not its land.</summary>
    private static double? SizeAt(CommunityDef community, Area[] borders, Position place, float margin) => borders.Length > 0
        ? borders.Where(border => border.Contains(place, margin)).Min(border => (double?)AreaShape.SizeOf(border.Shape))
        : community.Territory.Where(circle => circle.Contains(place, margin)).Min(circle => (double?)(Math.PI * circle.Radius * circle.Radius));
}
