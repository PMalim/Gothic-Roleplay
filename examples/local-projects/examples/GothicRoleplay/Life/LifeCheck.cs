namespace GothicRoleplay.Life;

internal static class LifeCheck
{
    /// <summary>Puts the name of the entry before the problem.</summary>
    public static void Within(string where, Action check)
    {
        try
        {
            check();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"{where}: {error.Message}", error);
        }
    }

    public static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem + ".");
        }
    }
}
