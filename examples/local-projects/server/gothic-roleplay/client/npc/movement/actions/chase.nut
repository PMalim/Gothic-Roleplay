// Runs after a moving target.
class BtChaseAction extends NpcAction {
    motion = null;
    finished = false;
    result = false;
    finishedAt = 0;
    why = "";
    kind = "";
    target = -1;
    distance = 150.0;
    flags = 0;
    timeout = 8000;

    constructor(target, distance, flags, timeout) {
        this.target = target;
        this.distance = distance;
        this.flags = flags;
        this.timeout = timeout;
    }

    function onDeserialize(packet) {
        local target = packet.readInt16();
        local distance = packet.readFloat();
        local flags = packet.readUInt8();
        local timeout = packet.readUInt16();
        return BtChaseAction(target, distance, flags, timeout);
    }

    function getName() {
        return "BtChaseAction";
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

        npcbTrack(this, npc_id, (flags & 1) != 0, "goni");
        return true;
    }

    function onUpdate(npc_id) {
        local position = getPlayerPosition(npc_id);
        local goal = isPlayerCreated(target) ? getPlayerPosition(target) : null;

        if (position == null || goal == null) {
            return npcbFinish(this, false, "target is gone");
        }

        if (
            getDistance2d(position.x, position.z, goal.x, goal.z) <= distance
            && fabs(position.y - goal.y) < 300.0
        ) {
            return npcbFinish(this, true, "dobiegl", (flags & 8) != 0);
        }

        if (motion.elapsed() >= timeout) {
            return npcbFinish(this, false, "out of time");
        }

        if (!motion.stepAround(position, goal.x, goal.z)) {
            return npcbFinish(this, false, "zablokowany");
        }

        return false;
    }
}
