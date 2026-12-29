// The hero at a station: the game plays the work, the server is asked for the recipes once it has begun.
CraftWaitLimit <- 2500;
CraftNextWait <- 700;

CraftWork <- {
    scheme = "",
    since = 0,
    asked = false,
    leaving = false,
    // When to walk away, unless the window comes back after the last piece. 0: never.
    leaveAt = 0,
};

function craftIsWorking() {
    return CraftWork.scheme != "";
}

function craftWorkBegin(scheme) {
    if (CraftWork.scheme == scheme && !CraftWork.leaving) {
        return;
    }

    CraftWork.scheme = scheme;
    CraftWork.since = getTickCount();
    CraftWork.asked = false;
    CraftWork.leaving = false;
    CraftWork.leaveAt = 0;
}

function craftWorkAsk() {
    if (!CraftWork.asked && !CraftWork.leaving) {
        CraftWork.asked = true;
        CSharpProtocol.send(CraftOpenMessage(CraftWork.scheme));
    }
}

// The hero puts the tool away and steps back with the animations of the game.
function craftWorkLeave() {
    if (craftIsWorking() && !CraftWork.leaving) {
        CraftWork.leaving = true;
        CraftWork.leaveAt = 0;
        useClosestMobQueued(heroId, CraftWork.scheme, -1);
    }
}

function craftWorkEnd() {
    CraftWork.scheme = "";
    CraftWork.leaving = false;
    CraftWork.leaveAt = 0;
    Ui.closeView("player.crafting");

    if (ItemWork.lasting) {
        itemWorkStop();
    }
}

addEventHandler("onMobInterStartInteraction", function(id, mob) {
    local scheme = id == heroId ? craftStationScheme(mob) : null;
    if (scheme == null) {
        return;
    }

    if (playerFocusBlocked()) {
        cancelEvent();
        return;
    }

    craftWorkBegin(scheme);
});

addEventHandler("onMobInterStateChange", function(id, mob, from, to) {
    local scheme = id == heroId && to == 1 ? craftStationScheme(mob) : null;
    if (scheme != null && !CraftWork.leaving) {
        craftWorkBegin(scheme);
        craftWorkAsk();
    }
});

addEventHandler("onMobInterStopInteraction", function(id, mob) {
    if (id == heroId && craftIsWorking() && craftStationScheme(mob) != null) {
        craftWorkEnd();
    }
});

addEventHandler("onRender", function() {
    if (!craftIsWorking()) {
        return;
    }

    // The game would open its own dialogue about forging and brewing.
    playerBedSilence();

    local now = getTickCount();
    if (now - CraftWork.since >= CraftWaitLimit) {
        craftWorkAsk();
    }

    if (CraftWork.leaveAt != 0 && now >= CraftWork.leaveAt) {
        craftWorkLeave();
    }
});
