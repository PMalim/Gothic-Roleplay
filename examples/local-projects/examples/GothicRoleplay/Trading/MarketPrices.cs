namespace GothicRoleplay.Trading;

/// <summary>
/// How today's price differs from the ordinary one: an empty shelf makes a thing dearer, a pile somebody sold makes it
/// cheaper, tended fields make food cheaper and a raid makes everything dearer.
/// </summary>
public static class MarketPrices
{
    private const double Emptiest = 1.4;
    private const double Fullest = 0.8;
    private const double WorstSoil = 1.3;
    private const double BestSoil = 0.75;

    /// <param name="amount">Pieces on the shelf now.</param>
    /// <param name="usual">Pieces on the list of the market; 0: only what players sold.</param>
    public static double OfShelf(int amount, int usual)
    {
        if (usual <= 0)
        {
            return 1;
        }

        double full = (double)amount / usual;
        return full <= 1
            ? Emptiest + (1 - Emptiest) * full
            : Math.Max(Fullest, 1 - (full - 1) * (1 - Fullest));
    }

    /// <param name="soil">The state of the soil from 0 to 100; 50 is ordinary.</param>
    public static double OfSoil(double soil) => soil >= 50
        ? 1 - (soil - 50) / 50 * (1 - BestSoil)
        : 1 + (50 - soil) / 50 * (WorstSoil - 1);

    public static bool IsFood(string item) =>
        item.StartsWith("ITFO", StringComparison.OrdinalIgnoreCase) || item.StartsWith("ITPL", StringComparison.OrdinalIgnoreCase);
}
