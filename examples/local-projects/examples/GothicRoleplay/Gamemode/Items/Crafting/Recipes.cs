using GothicOnline.Commands;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Learning recipes and the command /recipes.</summary>
public sealed partial class Gamemode
{
    private void Learn(Player player, IReadOnlyList<string> recipes)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        ItemBook book = director.Content.Items;
        foreach (string recipe in recipes)
        {
            if (book.Recipes.TryGetValue(recipe, out RecipeDefinition? definition) && character.Learn(recipe))
            {
                Notify(player, Tr($"New recipe: {definition.Name} ({book.Stations[definition.Station].Name})"));
            }
        }

        SavePlayer(player, character);
    }

    /// <summary>Whether the item teaches only what the player already knows. Then it would be wasted.</summary>
    private bool TeachesNothing(Player player, ItemDefinition definition)
    {
        RecipeEffect[] lessons = [.. definition.Effects.OfType<RecipeEffect>()];
        IReadOnlySet<string> known = RecipesOf(player);
        return lessons.Length > 0
            && lessons.Length == definition.Effects.Count
            && lessons.All(lesson => lesson.Recipes.All(known.Contains));
    }

    [Command("recipes", Permission = Accounts.AdminList.Permission, Description = "recipes you know; tests: /recipes learn <id|*>, /recipes forget")]
    private string Recipes(Player caller, string action = "list", string recipe = "*")
    {
        ItemBook book = director.Content.Items;
        if (!TryCharacter(caller, out PlayerCharacter? character))
        {
            return Tr("You are not in the world yet.");
        }

        using var _ = causes.Begin("command", "/recipes");
        switch (action.ToLowerInvariant())
        {
            case "learn":
                string[] lessons = recipe == "*" ? [.. book.Recipes.Keys] : [recipe];
                if (!lessons.All(book.Recipes.ContainsKey))
                {
                    return Tr($"There is no recipe '{recipe}'. There are: {string.Join(", ", book.Recipes.Keys)}");
                }

                Learn(caller, lessons);
                return Tr($"Recipes you know: {character.Recipes.Count}.");

            case "forget":
                character.ForgetRecipes();
                SavePlayer(caller, character);
                return Tr("You no longer know any recipe.");

            default:
                string[] known = [.. book.Recipes
                    .Where(item => character.Recipes.Contains(item.Key))
                    .Select(item => $"{item.Value.Name} ({book.Stations[item.Value.Station].Name})")];
                return known.Length > 0 ? string.Join(", ", known) : Tr("You do not know any recipe.");
        }
    }
}
