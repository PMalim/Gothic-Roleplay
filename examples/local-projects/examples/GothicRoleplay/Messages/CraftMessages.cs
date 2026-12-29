using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Models at which the client opens the crafting window instead of the game's action (e.g. BSANVIL).</summary>
[Message(30)]
public sealed record CraftStationsMessage(string[] Schemes);

/// <summary>Client → server: the player used a station. During work: put it down.</summary>
[Message(31)]
public sealed record CraftOpenMessage(string Scheme);

/// <summary>
/// Recipes the player knows at this station. Unknown: how many others they do not know yet. Needs: lines
/// "instance|name|needed|has". Obstacles: what the player lacks (empty: nothing).
/// </summary>
[Message(32)]
public sealed record CraftMessage(
    string Station,
    int Unknown,
    string[] Recipes,
    string[] Items,
    string[] Titles,
    int[] Amounts,
    int[] Millis,
    string[] Needs,
    string[] Obstacles);

/// <param name="IsPosed">The game already plays the work at the station, with the tool in the hand.</param>
[Message(33)]
public sealed record CraftRequestMessage(string Recipe, int Amount, bool IsPosed);

/// <summary>Piece Number of Amount is being made, ready in Millis ms. An empty Title: the work ends.</summary>
[Message(34)]
public sealed record CraftProgressMessage(string Title, int Number, int Amount, int Millis);
