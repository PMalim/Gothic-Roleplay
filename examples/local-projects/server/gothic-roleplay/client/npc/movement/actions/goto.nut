// Walks or runs to a point.
class BtGotoAction extends NpcAction {
    motion = null;
    finished = false;
    result = false;
    finishedAt = 0;
    why = "";
    kind = "";
    x = 0.0;
    y = 0.0;
    z = 0.0;
    distance = 100.0;
    flags = 0;
    timeout = 20000;
    points = null;
    index = 0;
    shortcutAt = 0;

    constructor(x, y, z, distance, flags, timeout) {
        this.x = x;
        this.y = y;
        this.z = z;
        this.distance = distance;
        this.flags = flags;
        this.timeout = timeout;
    }

    function onDeserialize(packet) {
        local x = packet.readFloat();
        local y = packet.readFloat();
        local z = packet.readFloat();
        local distance = packet.readFloat();
        local flags = packet.readUInt8();
        local timeout = packet.readInt32();
        return BtGotoAction(x, y, z, distance, flags, timeout);
    }

    function getName() {
        return "BtGotoAction";
    }

    function onDeinit(npc_id) {
        npcbDeinit(this);
    }

    function getResult(npc_id) {
        return result;
    }

    function count() {
        return points == null ? 0 : points.len() / 3;
    }

    function onInit(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null) {
            return false;
        }

        npcbTrack(this, npc_id, (flags & 1) != 0, "idzie");
        motion.canHop = (flags & 4) != 0;
        if ((flags & 2) != 0 && !npcbClearBetween(position.x, position.y, position.z, x, y, z)) {
            points = npcbRoute(position, x, y, z);
        }

        if (points == null) {
            points = [x, y, z];
        }

        return true;
    }

    function shortcut(position) {
        for (local checks = 0; checks < 3 && index + 1 < count(); checks++) {
            local offset = (index + 1) * 3;
            if (fabs(points[offset + 1] - position.y) > 250.0) {
                break;
            }

            if (
                !npcbClearBetween(
                    position.x,
                    position.y,
                    position.z,
                    points[offset],
                    points[offset + 1],
                    points[offset + 2]
                )
            ) {
                break;
            }

            index++;
        }
    }

    function onUpdate(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null) {
            return npcbFinish(this, false, "no position");
        }

        if (getDistance2d(position.x, position.z, x, z) <= distance) {
            return npcbFinish(this, true, "arrived");
        }

        if (motion.elapsed() >= timeout) {
            return npcbFinish(this, false, "out of time");
        }

        local now = getTickCount();
        if (now >= shortcutAt) {
            shortcutAt = now + NpcbAi.shortcutMs;
            shortcut(position);
        }

        while (
            index + 1 < count()
            && getDistance2d(position.x, position.z, points[index * 3], points[index * 3 + 2])
                <= NpcbAi.waypointReached
        ) {
            index++;
        }

        if (!motion.stepTo(position, points[index * 3], points[index * 3 + 2])) {
            return npcbFinish(this, false, "zablokowany");
        }

        return false;
    }
}
