// The list of recipes.
CraftColumns <- 4;
CraftRows <- 4;

class CraftList {
    view = null;
    grid = null;
    recipes = null;
    clickedId = "";
    clickedAt = 0;

    constructor(owner, parent) {
        view = owner.weakref();
        recipes = [];

        grid = parent.add(UiGrid({
            columns = CraftColumns,
            gap = 6,
            flex = 1,
            h = heightFor(68),
            responsive = {
                medium = { h = heightFor(60) },
                small = { h = heightFor(54) },
            },
        }));
    }

    function heightFor(tile) {
        return CraftRows * tile + (CraftRows - 1) * 6 + 6;
    }

    function show(list) {
        recipes = list;
        grid.clear();

        local part = this;
        local rows = uiMax(CraftRows, (recipes.len() + CraftColumns - 1) / CraftColumns);

        for (local i = 0; i < rows * CraftColumns; i++) {
            local recipe = i < recipes.len() ? recipes[i] : null;
            local tile = grid.add(UiFlatItem(playerBox(68, 60, 54, {
                onClick = @(tile) part.clicked(tile),
            })));

            if (recipe == null) {
                tile.set({ interactive = false });
                continue;
            }

            tile.set({
                instance = recipe.instance,
                amount = recipe.amount,
                tooltip = recipe.title,
                tag = recipe.id,
            });
        }
    }

    function find(id) {
        foreach (recipe in recipes) {
            if (recipe.id == id) {
                return recipe;
            }
        }

        return null;
    }

    function mark(id) {
        foreach (tile in grid.children) {
            tile.set({ selected = id != "" && tile.tag == id });
        }
    }

    function clicked(tile) {
        local now = getTickCount();
        local isDouble = tile.tag == clickedId && now - clickedAt < 400;
        clickedId = isDouble ? "" : tile.tag;
        clickedAt = now;
        view.select(tile.tag);

        if (isDouble) {
            view.craft();
        }
    }
}
