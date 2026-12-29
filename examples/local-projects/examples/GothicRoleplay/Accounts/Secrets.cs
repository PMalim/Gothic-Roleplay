using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GothicRoleplay.Accounts;

/// <summary>Password hashes and recovery codes. The database holds neither the password nor the code.</summary>
public static class Secrets
{
    private const string Method = "pbkdf2-sha512";
    private const int Rounds = 210_000;
    private const int SaltLength = 16;
    private const int HashLength = 32;
    private const int CodeGroups = 4;
    private const int CodeGroupLength = 4;
    /// <summary>Without characters that are easy to confuse when copied by hand.</summary>
    private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>Compared when there is no such account, so the answer takes the same time.</summary>
    public static string Nobody { get; } = Hash("");

    public static string Hash(string secret)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltLength);
        byte[] hash = Derive(secret, salt, Rounds);
        return string.Join('$', Method, Rounds.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public static bool Matches(string secret, string stored)
    {
        string[] parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != Method || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int rounds))
        {
            return false;
        }

        byte[] hash = Derive(secret, Convert.FromBase64String(parts[2]), rounds);
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parts[3]));
    }

    public static string NewCode() =>
        string.Join('-', Enumerable.Range(0, CodeGroups).Select(_ => RandomNumberGenerator.GetString(CodeLetters, CodeGroupLength)));

    /// <summary>A code copied in lower case or without dashes fits too.</summary>
    public static string PlainCode(string code) =>
        string.Concat(code.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    /// <summary>64 hexadecimal digits, as long as a proof of a password.</summary>
    public static string NewToken() => RandomNumberGenerator.GetHexString(2 * HashLength, lowercase: true);

    public static bool IsToken(string text) => text.Length == 2 * HashLength && text.All(char.IsAsciiHexDigit);

    /// <summary>A token is random, so it needs no salt and no slow hash.</summary>
    public static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static byte[] Derive(string secret, byte[] salt, int rounds) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(secret), salt, rounds, HashAlgorithmName.SHA512, HashLength);
}
