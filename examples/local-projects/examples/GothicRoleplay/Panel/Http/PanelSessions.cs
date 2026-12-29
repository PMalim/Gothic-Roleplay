using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace GothicRoleplay.Panel.Http;

/// <summary>Signing in with a password: sessions, and a block of an address after several wrong tries.</summary>
internal sealed class PanelSessions(string password, TimeProvider clock)
{
    public static readonly TimeSpan Longest = TimeSpan.FromHours(12);
    private const int TokenBytes = 32;
    private const int MostFailures = 5;
    private const int MostAddresses = 10_000;
    private static readonly TimeSpan Idle = TimeSpan.FromHours(2);
    private static readonly TimeSpan LockTime = TimeSpan.FromMinutes(1);

    private readonly byte[] expected = Hash(password);
    private readonly ConcurrentDictionary<string, (DateTimeOffset Created, DateTimeOffset Seen)> sessions = new();
    private readonly ConcurrentDictionary<string, (int Count, DateTimeOffset LockedUntil)> failures = new();

    private DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>How long this address still has to wait; zero: it may try.</summary>
    public TimeSpan LockOf(string address) =>
        failures.TryGetValue(address, out var failure) && failure.LockedUntil > Now ? failure.LockedUntil - Now : TimeSpan.Zero;

    /// <summary>Token of a new session, or null for a wrong password.</summary>
    public string? Open(string address, string attempt)
    {
        if (!CryptographicOperations.FixedTimeEquals(Hash(attempt), expected))
        {
            if (failures.Count > MostAddresses)
            {
                failures.Clear();
            }

            failures.AddOrUpdate(address, _ => (1, default), (_, known) => known.Count + 1 >= MostFailures ? (0, Now + LockTime) : (known.Count + 1, default));
            return null;
        }

        failures.TryRemove(address, out _);
        foreach (string old in sessions.Where(session => IsOver(session.Value)).Select(session => session.Key))
        {
            sessions.TryRemove(old, out _);
        }

        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes));
        sessions[token] = (Now, Now);
        return token;
    }

    public bool IsOpen(string token)
    {
        if (!sessions.TryGetValue(token, out var session))
        {
            return false;
        }

        if (IsOver(session))
        {
            sessions.TryRemove(token, out _);
            return false;
        }

        // Only an existing session: a logout running at the same time must win.
        sessions.TryUpdate(token, (session.Created, Now), session);
        return true;
    }

    public void Close(string token) => sessions.TryRemove(token, out _);

    private bool IsOver((DateTimeOffset Created, DateTimeOffset Seen) session) =>
        Now - session.Created > Longest || Now - session.Seen > Idle;

    private static byte[] Hash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));
}
