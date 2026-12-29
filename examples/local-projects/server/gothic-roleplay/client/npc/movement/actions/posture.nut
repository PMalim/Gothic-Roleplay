// The step of turning in place plays on its own layer (20) and repeats itself until it is stopped by name. getPlayerAni
// shows only the main layer, so a forgotten step cannot be seen: it is stopped again now and then (docs/gothic-roleplay.md).
NpcbPosture <- {
    steps = ["T_RUNTURNL", "T_RUNTURNR"],
    checkEvery = 1000,
    // Somebody else's client leads the NPC, so the turn may still be going on.
    checkOthersEvery = 3,
    checkAt = 0,
    round = 0,
    turning = {},
};

function npcbStopTurnSteps(id) {
    foreach (step in NpcbPosture.steps) {
        stopAni(id, step);
    }
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (now < NpcbPosture.checkAt) {
        return;
    }

    NpcbPosture.checkAt = now + NpcbPosture.checkEvery;
    NpcbPosture.round++;
    local withOthers = NpcbPosture.round % NpcbPosture.checkOthersEvery == 0;

    foreach (id in getStreamedPlayers()) {
        if (id == heroId || !isRemoteNpc(id) || id in NpcbPosture.turning || getPlayerInstance(id) != "PC_HERO") {
            continue;
        }

        if (withOthers || isNpcHosted(id)) {
            npcbStopTurnSteps(id);
        }
    }
});

addEventHandler("onPlayerDestroy", function(id) {
    if (id in NpcbPosture.turning) {
        delete NpcbPosture.turning[id];
    }
});
