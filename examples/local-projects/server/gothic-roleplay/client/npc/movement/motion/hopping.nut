// A hop over an obstacle, frame by frame.
function NpcbMotion::hopStep() {
    local now = getTickCount();
    local progress = (now - hop.start).tofloat() / NpcbAi.hopMillis;

    if (progress > 1.0) {
        progress = 1.0;
    }

    local x = hop.fromX + (hop.toX - hop.fromX) * progress;
    local z = hop.fromZ + (hop.toZ - hop.fromZ) * progress;

    local y =
        hop.fromY
        + (hop.toY - hop.fromY) * progress
        + 4.0 * NpcbAi.hopHeight * progress * (1.0 - progress);

    try {
        setPlayerPosition(npc, x, y, z);
    } catch (error) {
        progress = 1.0;
    }

    if (progress >= 1.0) {
        hop = null;
        stuck = 0;
        checkAt = now + NpcbAi.stuckMs;
        checkX = x;
        checkZ = z;
    }

    return true;
}

function NpcbMotion::land() {
    if (hop == null) {
        return;
    }

    local landing = hop;
    hop = null;

    try {
        if (isPlayerCreated(npc)) {
            setPlayerPosition(npc, landing.toX, landing.toY, landing.toZ);
        }
    } catch (error) {}
}
