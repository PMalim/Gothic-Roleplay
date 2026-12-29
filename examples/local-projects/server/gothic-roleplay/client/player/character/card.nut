// What the server told about the own character, and the description being written.
CharacterDescriptionLength <- 600;

CharacterCard <- {
    loaded = false,
    description = "",
    draft = null,
    guild = "",
    home = "",
    calling = "",
    perks = [],
    playMinutes = 0,
    unknownRecipes = 0,
    recipes = [],
    tab = "stats",
};

function characterDraft() {
    return CharacterCard.draft != null ? CharacterCard.draft : CharacterCard.description;
}

function characterWrite(text) {
    CharacterCard.draft = text != CharacterCard.description ? text : null;
}

function characterDescriptionSaved(text) {
    CharacterCard.description = text;
    CharacterCard.draft = null;
}

function characterCardForget() {
    CharacterCard.loaded = false;
    CharacterCard.recipes = [];
    CharacterCard.perks = [];
    characterDescriptionSaved("");
}

function characterCardRead(message) {
    CharacterCard.loaded = true;
    CharacterCard.description = message.description;
    CharacterCard.guild = message.guild;
    CharacterCard.home = message.home;
    CharacterCard.calling = message.calling;
    CharacterCard.perks = message.perks;
    CharacterCard.playMinutes = message.playMinutes;
    CharacterCard.unknownRecipes = message.unknownRecipes;
    CharacterCard.recipes = [];

    foreach (i, name in message.recipeNames) {
        CharacterCard.recipes.append({
            name = name,
            instance = message.recipeItems[i],
            amount = message.recipeAmounts[i],
            station = message.recipeStations[i],
            needs = message.recipeNeeds[i],
        });
    }
}
