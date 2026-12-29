// One walk of an NPC: turning, the running animation and noticing obstacles.
class NpcbMotion {
    npc = -1;
    walk = false;
    started = 0;
    checkAt = 0;
    checkX = 0.0;
    checkZ = 0.0;
    stuck = 0;
    ani = null;
    aniSince = 0;
    aimX = 0.0;
    aimZ = 0.0;
    hop = null;
    canHop = false;
    detours = 0;
    detourUntil = 0;
    turning = false;
    heading = 0.0;
    headingAt = 0;
    handsFree = false;

    constructor(npc, walk) {
        if (npc in NpcbStand) {
            delete NpcbStand[npc];
        }

        this.npc = npc;
        this.walk = walk;
        started = getTickCount();
        local position = getPlayerPosition(npc);
        checkAt = started + NpcbAi.stuckMs;
        checkX = position.x;
        checkZ = position.z;
    }

    function elapsed() {
        return getTickCount() - started;
    }

    function prefix() {
        local mode = getPlayerWeaponMode(npc);
        return (mode != null && mode in NpcbAi.prefix) ? NpcbAi.prefix[mode] : "";
    }

    function stepTo(position, x, z) {
        aimX = x;
        aimZ = z;

        if (!handsFree) {
            handsFree = npcbWorkPutAway(npc, walk ? elapsed() : NpcbWork.putAwayTime);
            if (!handsFree) {
                checkAt = getTickCount() + NpcbAi.stuckMs;
                return true;
            }
        }

        if (hop != null) {
            return hopStep();
        }

        local dx = x - position.x;
        local dz = z - position.z;
        local length = sqrt(dx * dx + dz * dz);

        if (length < 0.001) {
            return true;
        }

        local ux = dx / length;
        local uz = dz / length;

        setPlayerAngle(
            npc,
            steer(getVectorAngle(position.x, position.z, position.x + ux, position.z + uz)),
            false
        );

        playLoop();
        local now = getTickCount();

        if (now >= checkAt) {
            stuck = getDistance2d(position.x, position.z, checkX, checkZ) < NpcbAi.stuckDistance
                ? stuck + 1
                : 0;

            checkAt = now + NpcbAi.stuckMs;
            checkX = position.x;
            checkZ = position.z;
        }

        if (stuck < NpcbAi.stuckChecks) {
            return true;
        }

        if (!canHop || !npcbHopStart(this, position, ux, uz)) {
            return false;
        }

        stuck = 0;
        return hopStep();
    }
}
