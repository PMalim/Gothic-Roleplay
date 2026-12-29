using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Orders a client to scan the terrain with rays (npc/navigation): corner of the area, heights, side of a cell in cm and the
/// number of cells. Width 0: stop.
/// </summary>
[Message(6)]
public sealed record NavScanStartMessage(int Id, float X, float Z, float Top, float Bottom, int Cell, int Width, int Height);

/// <summary>
/// Client → server: a row of the scan. Counts: how many cells above each other in every column; Heights and Links: one per
/// cell, from the top.
/// </summary>
[Message(7)]
public sealed record NavScanRowMessage(int Id, int Row, byte[] Counts, short[] Heights, byte[] Links);

/// <summary>
/// Client → server: the end of the scan (empty Error: success), the number of rays and the time of the work itself.
/// </summary>
[Message(8)]
public sealed record NavScanDoneMessage(int Id, int Rays, int WorkMs, string Error);

/// <summary>Client → server: the grid preview wants the cells around this point.</summary>
[Message(9)]
public sealed record NavViewRequestMessage(float X, float Y, float Z);

/// <summary>
/// The grid preview: horizontal strips of cells (kind: 0 cut off or right at a wall, 1 near a wall, 2 free, 3 a separate
/// island). Cell 0: no cells.
/// </summary>
[Message(10)]
public sealed record NavViewMessage(bool Enabled, float X, float Z, int Cell, byte[] Column, byte[] Row, byte[] Length, short[] From, short[] To, byte[] Kind);
