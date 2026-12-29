namespace GothicRoleplay.Life;

/// <summary>A chest anybody can walk up to: a storage of a farm, a town or a camp, or a hoard that is nobody's.</summary>
/// <param name="Id">The same after every start, because things are saved under it.</param>
/// <param name="Title">Empty: an ordinary chest without a name.</param>
/// <param name="Contents">What it is refilled with, its lock and its owner.</param>
public sealed record Store(string Id, string Title, Position Place, double Reach, Treasure Contents)
{
    /// <summary>The community it belongs to; empty: nobody's.</summary>
    public string Owner => Contents.Community;
    public int Pins => Contents.Pins;
}
