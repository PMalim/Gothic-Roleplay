using GothicRoleplay.Life;

namespace GothicRoleplay.Persistence.Life;

/// <summary>Everything players share, read once at the start of the server.</summary>
public sealed record SavedLife(
    IReadOnlyList<(string Chest, string Item, int Amount)> Chests,
    IReadOnlyList<Notice> Notices,
    IReadOnlyList<Letter> Letters,
    IReadOnlyList<Company> Companies,
    IReadOnlyList<Lease> Leases,
    IReadOnlyList<(string Owner, string Item, int Price)> Prices);
