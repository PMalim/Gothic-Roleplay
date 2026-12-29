// Runs away from a point.
class BtFleeAction extends NpcAction {
    motion = null;
    finished = false;
    result = false;
    finishedAt = 0;
    why = "";
    kind = "";
    x = 0.0;
    y = 0.0;
    z = 0.0;
    distance = 2500.0;
    timeout = 10000;
    turn = 0;

    constructor(x, y, z, distance, timeout) {
        this.x = x;
        this.y = y;
        this.z = z;
        this.distance = distance;
        this.timeout = timeout;
    }

    function onDeserialize(packet) {
        local x = packet.readFloat();
        local y = packet.readFloat();
        local z = packet.readFloat();
        local distance = packet.readFloat();
        local timeout = packet.readUInt16();
        return BtFleeAction(x, y, z, distance, timeout);
    }

    function getName() {
        return "BtFleeAction";
    }

    function onDeinit(npc_id) {
        npcbDeinit(this);
    }

    function getResult(npc_id) {
        return result;
    }

    function onInit(npc_id) {
        if (getPlayerPosition(npc_id) == null) {
            return false;
        }

        npcbTrack(this, npc_id, false, "ucieka");
        return true;
    }

    function onUpdate(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null) {
            return npcbFinish(this, false, "no position");
        }

        local away = getDistance2d(position.x, position.z, x, z);
        if (away >= distance) {
            return npcbFinish(this, true, "uciekl");
        }

        if (motion.elapsed() >= timeout) {
            return npcbFinish(this, false, "out of time");
        }

        local ux = position.x - x;
        local uz = position.z - z;
        local length = sqrt(ux * ux + uz * uz);

        if (length < 1.0) {
            ux = 1.0;
            uz = 0.0;
        } else {
            ux /= length;
            uz /= length;
        }

        if (turn != 0) {
            local radians = turn * PI / 180.0;
            local cosine = cos(radians);
            local sine = sin(radians);
            local rx = ux * cosine - uz * sine;
            local rz = ux * sine + uz * cosine;
            ux = rx;
            uz = rz;
        }

        if (
            !npcbClearBetween(
                position.x,
                position.y,
                position.z,
                position.x + ux * 200.0,
                position.y,
                position.z + uz * 200.0
            )
        ) {
            turn = turn == 0 ? 60 : (turn > 0 ? -60 : 90);
        }

        if (!motion.stepTo(position, position.x + ux * 400.0, position.z + uz * 400.0)) {
            return npcbFinish(this, false, "osaczony");
        }

        return false;
    }
}
