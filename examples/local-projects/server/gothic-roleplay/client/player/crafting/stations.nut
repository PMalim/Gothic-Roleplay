// Recognizes stations of the world. Walking up to one and working at it belong to the game.
CraftStations <- { schemes = {} };

function craftStationScheme(mob) {
    local scheme = mob.scemeName.toupper();
    return scheme in CraftStations.schemes ? scheme : null;
}

// Without this the game wants an ingredient in the hand, e.g. hot steel at the anvil.
addEventHandler("onTakeFocus", function(type, id, name) {
    if (type != VOB_MOB_INTER) {
        return;
    }

    local mob = MobInter(getFocusVob());
    if (craftStationScheme(mob) != null) {
        mob.useWithItem = "";
    }
});
