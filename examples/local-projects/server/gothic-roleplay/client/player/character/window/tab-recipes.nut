// Tab: known recipes.
class CharacterRecipesTab {
    constructor(body, view) {
        local list = body.add(UiPanel({ h = "92%", gap = 6 }));
        local station = "";

        foreach (recipe in CharacterCard.recipes) {
            if (recipe.station != station) {
                station = recipe.station;
                list.add(UiText({ text = station, color = UiTheme.flatTitle }));
            }

            addRecipe(list, recipe);
        }

        if (CharacterCard.recipes.len() == 0) {
            list.add(UiText({
                text = CharacterCard.loaded
                    ? tr("You do not know any recipe yet. Read one or learn it from somebody.")
                    : tr("Waiting for the server..."),
                wrap = true,
                align = "center",
                color = UiTheme.flatDim,
            }));
        }

        body.add(UiText({
            text = tr("Recipes you do not know yet: ") + CharacterCard.unknownRecipes,
            align = "center",
            visible = CharacterCard.loaded && CharacterCard.unknownRecipes > 0,
            color = UiTheme.flatDim,
        }));
    }

    function addRecipe(list, recipe) {
        local row = list.add(UiRow({ gap = 12 }));
        row.add(UiFlatItem({ w = 48, h = 48, instance = recipe.instance, amount = recipe.amount, interactive = false }));

        local texts = row.add(UiPanel({ flex = 1, gap = 2, scroll = "none" }));
        texts.add(UiText({ text = recipe.name, color = UiTheme.flatValue }));
        texts.add(UiText({ text = recipe.needs, wrap = true, color = UiTheme.flatDim }));
    }
}
