namespace GothicRoleplay.Items;

/// <summary>Work in progress at a station: how many pieces were ordered and how many are done.</summary>
/// <param name="recipeId">The key of the recipe in crafting.json.</param>
public sealed class CraftOrder(string station, RecipeDefinition recipe, int amount, string recipeId = "")
{
    public string RecipeId { get; } = recipeId;
    public string Station { get; } = station;
    public RecipeDefinition Recipe { get; } = recipe;
    public int Amount { get; } = amount;
    public int Made { get; set; }
    public double Seconds => Recipe.Seconds * Amount;

    /// <summary>How many pieces should be ready after so much work.</summary>
    public int DueAfter(TimeSpan worked) =>
        Math.Clamp((int)Math.Floor(worked.TotalSeconds / Recipe.Seconds + 0.0001), 0, Amount);
}
