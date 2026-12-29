using System.Text.Json.Serialization;

namespace GothicRoleplay.Items;

/// <summary>
/// A kind of station, e.g. an anvil. Schemes: beginnings of model names from the game (BSANVIL_OC.MDS → BSANVIL).
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StationDefinition
{
    public string Name { get; init; } = "";
    /// <summary>Empty: the station stands only where life.json has a place with it.</summary>
    public List<string> Schemes { get; init; } = [];
    /// <summary>Animation of the work, from the section "animations".</summary>
    public string Animation { get; init; } = "";
    /// <summary>The item seen in the hand during work.</summary>
    public string? Tool { get; init; }

    internal void Check(string where, ItemBook book)
    {
        if (Name.Length == 0 || !book.Animations.ContainsKey(Animation))
        {
            throw new InvalidDataException(Tr($"{where}: needs 'name', and 'animation' from the section 'animations'."));
        }
    }
}
