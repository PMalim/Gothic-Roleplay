namespace GothicRoleplay.Accounts;

/// <summary>What an account form may send. The password arrives already as a SHA-256 hash made in the game.</summary>
public static class AccountRules
{
    public const int ShortestLogin = 3;
    public const int LongestLogin = 20;
    private const int ProofLength = 64;

    public static string? ProblemWith(string login, string proof)
    {
        if (login.Length is < ShortestLogin or > LongestLogin || !login.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '_' or '-' or '.'))
        {
            return Tr($"A user name has from {ShortestLogin} to {LongestLogin} characters: plain letters, digits, a dot, _ or -.");
        }

        return proof.Length == ProofLength && proof.All(char.IsAsciiHexDigit) ? null : Tr("The client sent no password. Join the server again.");
    }
}
