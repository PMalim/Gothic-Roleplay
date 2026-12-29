// Every frame: late stands and NPCs that got stuck.
addEventHandler("onRender", function() {
    local now = getTickCount();
    local drop = [];

    foreach (npc, wait in NpcbStand) {
        if (now < wait.at) {
            continue;
        }

        drop.append(npc);
        if (
            isPlayerCreated(npc)
            && wait.motion.ani != null
            && getPlayerAni(npc) == wait.motion.ani
        ) {
            wait.motion.stand();
        }
    }

    foreach (npc in drop) {
        delete NpcbStand[npc];
    }
});
