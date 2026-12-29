namespace GothicRoleplay.Items;

/// <summary>Teaches recipes from crafting.json. An item that teaches only known ones cannot be used.</summary>
public sealed record RecipeEffect : ItemEffect
{
    public List<string> Recipes { get; init; } = [];

    public override void Apply(IItemUser user, string item, ItemBook book) => user.Learn(Recipes);

    public override IEnumerable<EffectLine> Describe(ItemBook book) => Recipes
        .Select(recipe => book.Recipes[recipe])
        .Select(recipe => new EffectLine(Tr($"Teaches: {recipe.Name}"), book.Stations[recipe.Station].Name));

    internal override void Check(string where, ItemBook book)
    {
        base.Check(where, book);
        Require(Recipes.Count > 0, where, Tr("the effect 'recipe' has no 'recipes'."));
        foreach (string recipe in Recipes)
        {
            Require(book.Recipes.ContainsKey(recipe), where, Tr($"there is no recipe '{recipe}' in {ItemBook.CraftingFileName}."));
        }
    }
}
