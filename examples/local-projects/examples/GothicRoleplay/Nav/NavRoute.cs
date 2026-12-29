namespace GothicRoleplay.Nav;

/// <summary>
/// A point of a route: a place on the floor and how much room is around it (<see cref="NavMap.Clearance"/>); with more of it
/// the client cuts the bend wider.
/// </summary>
public readonly record struct NavPoint(Position At, byte Clearance);

/// <summary>
/// A route without its starting point. Exact: the last point is the goal itself and not the nearest free cell. Truncated:
/// too long for one order.
/// </summary>
public sealed record NavRoute(IReadOnlyList<NavPoint> Points, float Length, bool Exact, bool Truncated);

/// <summary>
/// None: there is no grid, we are outside it or the goal cannot be reached. Later: this server step ran out of time to
/// search.
/// </summary>
public enum NavAnswer { Found, None, Later }
