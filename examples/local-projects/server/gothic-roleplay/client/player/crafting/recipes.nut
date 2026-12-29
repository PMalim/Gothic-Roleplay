// Recipes the player can make, and what is missing.
function craftNeeds(text) {
    return split(text, "\n").map(function(line) {
        local parts = split(line, "|");
        return {
            instance = parts[0],
            title = parts[1],
            needed = parts[2].tointeger(),
            has = parts[3].tointeger(),
        };
    });
}

function craftPossible(needs) {
    local possible = CraftAmountLimit;
    foreach (need in needs) {
        possible = uiMin(possible, need.has / need.needed);
    }

    return possible;
}

function craftRecipes(message) {
    local recipes = [];
    foreach (i, id in message.recipes) {
        local needs = craftNeeds(message.needs[i]);
        recipes.append({
            id = id,
            instance = message.items[i],
            title = message.titles[i],
            amount = message.amounts[i],
            millis = message.millis[i],
            needs = needs,
            obstacle = message.obstacles[i],
            possible = craftPossible(needs),
        });
    }

    return recipes;
}

CraftAmountLimit <- 20;
