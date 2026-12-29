using System.Security.Cryptography;
using System.Text;

namespace GothicRoleplay;

/// <summary>Turns an account and a name into a key that says nothing about either. The secret stays on the server.</summary>
public sealed class PlayerIdentity
{
    private const int SecretLength = 32;
    private const int KeyLength = 16;

    private readonly byte[] secret;

    public PlayerIdentity(byte[] secret)
    {
        if (secret.Length != SecretLength)
        {
            throw new InvalidDataException($"The key of player identities must have {SecretLength} bytes.");
        }

        this.secret = secret;
    }

    public static PlayerIdentity Load(string file)
    {
        if (File.Exists(file))
        {
            return new PlayerIdentity(File.ReadAllBytes(file));
        }

        byte[] created = RandomNumberGenerator.GetBytes(SecretLength);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, created);
        return new PlayerIdentity(created);
    }

    public string KeyFor(string account, string nickname)
    {
        string identity = account.Trim() + "\n" + nickname.Trim().ToLowerInvariant();
        byte[] hash = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(identity));
        return Convert.ToHexStringLower(hash)[..KeyLength];
    }
}
