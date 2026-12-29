// Turns to a point with the steps of the game.
const NPCB_TURN_RATE = 260.0;
const NPCB_TURN_STEP = 35.0;
const NPCB_TURN_MILLIS = 2000;

class BtTurnAction extends NpcAction {
    x = 0.0;
    z = 0.0;
    heading = 0.0;
    updatedAt = 0;
    startedAt = 0;
    ani = null;
    result = false;

    constructor(x, z) {
        this.x = x;
        this.z = z;
    }

    function onDeserialize(packet) {
        local x = packet.readFloat();
        local z = packet.readFloat();
        return BtTurnAction(x, z);
    }

    function getName() {
        return "BtTurnAction";
    }

    function getResult(npc_id) {
        return result;
    }

    function left(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null || getDistance2d(position.x, position.z, x, z) < 1.0) {
            return 0.0;
        }

        local diff = getVectorAngle(position.x, position.z, x, z) - heading;
        while (diff > 180.0) {
            diff -= 360.0;
        }

        while (diff < -180.0) {
            diff += 360.0;
        }

        return diff;
    }

    function onInit(npc_id) {
        if (getPlayerPosition(npc_id) == null) {
            return false;
        }

        NpcbPosture.turning[npc_id] <- true;
        heading = getPlayerAngle(npc_id).tofloat();
        startedAt = getTickCount();
        updatedAt = startedAt;

        local diff = left(npc_id);
        if (fabs(diff) >= NPCB_TURN_STEP && getPlayerInstance(npc_id) == "PC_HERO") {
            ani = diff > 0.0 ? "T_RUNTURNR" : "T_RUNTURNL";
            playAni(npc_id, ani);
        }

        return true;
    }

    function onUpdate(npc_id) {
        local now = getTickCount();
        local diff = left(npc_id);
        local limit = NPCB_TURN_RATE * (now - updatedAt) / 1000.0;
        updatedAt = now;

        local isDone = fabs(diff) <= limit || now - startedAt >= NPCB_TURN_MILLIS;
        heading += isDone ? diff : (diff > 0.0 ? limit : -limit);
        setPlayerAngle(npc_id, heading, false);
        if (!isDone) {
            return false;
        }

        result = true;
        stopTurning(npc_id);
        return true;
    }

    function onDeinit(npc_id) {
        stopTurning(npc_id);
    }

    function stopTurning(npc_id) {
        if (npc_id in NpcbPosture.turning) {
            delete NpcbPosture.turning[npc_id];
        }

        if (ani == null) {
            return;
        }

        ani = null;
        if (isPlayerCreated(npc_id)) {
            npcbStopTurnSteps(npc_id);
        }
    }
}
