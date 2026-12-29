// The key that drinks the best potion.
QuickPotions <- [
    { key = GAME_LAME_HEAL, restores = "health", level = getPlayerHealth, limit = getPlayerMaxHealth },
    { key = GAME_LAME_POTION, restores = "mana", level = getPlayerMana, limit = getPlayerMaxMana },
];

function quickPotionChoose(restores, missing) {
    local best = null;
    local bestPower = 0;

    foreach (item in getEq()) {
        if (item == null || item.amount <= 0 || playerItemGroup(item) != "potion") {
            continue;
        }

        local entry = itemCatalogFind(item.instance);
        local power = entry != null ? entry[restores] : 0;
        if (power <= 0) {
            continue;
        }

        local better = bestPower < missing ? power > bestPower : power >= missing && power < bestPower;
        if (best == null || better) {
            best = item.instance;
            bestPower = power;
        }
    }

    return best;
}

function quickPotionDrink(potion) {
    local missing = potion.limit(heroId) - potion.level(heroId);
    if (missing <= 0) {
        return;
    }

    local instance = quickPotionChoose(potion.restores, missing);
    if (instance == null) {
        Ui.toast(tr("You have no suitable potion."));
        return;
    }

    itemUseSend(instance);
}

addEventHandler("onInit", function() {
    foreach (potion in QuickPotions) {
        disableLogicalKey(potion.key, true);
    }
});

addEventHandler("onKeyDown", function(key) {
    if (playerFocusBlocked()) {
        return;
    }

    foreach (potion in QuickPotions) {
        local keys = getLogicalKeyBinding(potion.key);
        if (keys != null && keys.find(key) != null) {
            quickPotionDrink(potion);
        }
    }
});
