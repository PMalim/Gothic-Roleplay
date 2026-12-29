// The hero kneels at a chest and works on its lock with the animations of the game.
LifeChest <- {
    // The kind of the chest, e.g. CHESTBIG; empty: the window was opened without one.
    scheme = "",
    isKneeling = false,
};

function lifeChestPlay(step) {
    playAni(heroId, "T_" + LifeChest.scheme + "_" + step);
}

// The server has opened a window: only now it is known that the chest may be touched.
function lifeChestKneel(kind) {
    local isChest = kind == "lock" || kind == "chest";
    if (isChest && LifeChest.scheme != "" && !LifeChest.isKneeling) {
        LifeChest.isKneeling = true;
        lifeChestPlay("STAND_2_S0");
    }
}

function lifeChestTurn(action) {
    if (LifeChest.isKneeling && (action == "left" || action == "right")) {
        lifeChestPlay(action == "left" ? "S0_PICKLEFT" : "S0_PICKRIGHT");
    }
}

function lifeChestLeave() {
    if (LifeChest.isKneeling && isPlayerDead(heroId) == false) {
        lifeChestPlay("S0_2_STAND");
    }

    LifeChest.isKneeling = false;
    LifeChest.scheme = "";
}
