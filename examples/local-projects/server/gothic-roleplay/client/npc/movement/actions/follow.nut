// Walks along a ready list of points.
class BtFollowAction extends NpcAction {
    motion = null;
    finished = false;
    result = false;
    finishedAt = 0;
    why = "";
    kind = "";
    distance = 100.0;
    flags = 0;
    timeout = 20000;
    points = null;
    index = 0;
    fromX = 0.0;
    fromZ = 0.0;

    constructor(distance, flags, timeout, points) {
        this.distance = distance;
        this.flags = flags;
        this.timeout = timeout;
        this.points = points;
    }

    function onDeserialize(packet) {
        local distance = packet.readFloat();
        local flags = packet.readUInt8();
        local timeout = packet.readInt32();
        local count = packet.readUInt8();
        local points = [];

        for (local i = 0; i < count * 4; i++) {
            points.append(packet.readFloat());
        }

        return BtFollowAction(distance, flags, timeout, points);
    }

    function getName() {
        return "BtFollowAction";
    }

    function onDeinit(npc_id) {
        npcbDeinit(this);
    }

    function getResult(npc_id) {
        return result;
    }

    function count() {
        return points.len() / 4;
    }

    function onInit(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null || count() == 0) {
            return false;
        }

        npcbTrack(this, npc_id, (flags & 1) != 0, "trasa");
        motion.canHop = (flags & 4) != 0;
        motion.turning = true;
        motion.heading = getPlayerAngle(npc_id).tofloat();
        motion.headingAt = getTickCount();
        fromX = position.x;
        fromZ = position.z;
        return true;
    }

    function away(position, number) {
        return getDistance2d(position.x, position.z, points[number * 4], points[number * 4 + 2]);
    }

    function passed(position, number) {
        local reach = points[number * 4 + 3];
        local gap = away(position, number);

        if (gap <= (reach * 0.4 > 35.0 ? reach * 0.4 : 35.0)) {
            return true;
        }

        if (gap > 120.0) {
            return false;
        }

        local px = points[number * 4];
        local pz = points[number * 4 + 2];
        local ax = number == 0 ? fromX : points[number * 4 - 4];
        local az = number == 0 ? fromZ : points[number * 4 - 2];
        return (px - ax) * (position.x - px) + (pz - az) * (position.z - pz) > 0.0;
    }

    function onUpdate(npc_id) {
        local position = getPlayerPosition(npc_id);
        if (position == null) {
            return npcbFinish(this, false, "no position");
        }

        local last = count() - 1;
        while (index < last && passed(position, index)) {
            index++;
        }

        if (index == last && (away(position, last) <= distance || passed(position, last))) {
            return npcbFinish(this, true, "arrived");
        }

        if (motion.elapsed() >= timeout) {
            return npcbFinish(this, false, "out of time");
        }

        local offset = index * 4;
        local targetX = points[offset];
        local targetZ = points[offset + 2];

        if (index < last) {
            local reach = points[offset + 3];
            local remaining = away(position, index);
            local nextX = points[offset + 4];
            local nextZ = points[offset + 6];
            local segment = getDistance2d(targetX, targetZ, nextX, nextZ);

            if (remaining < reach && segment > 1.0) {
                local blend = (reach - remaining) / segment;
                if (blend > 1.0) {
                    blend = 1.0;
                }

                targetX += (nextX - targetX) * blend;
                targetZ += (nextZ - targetZ) * blend;
            }
        }

        if (motion.stepTo(position, targetX, targetZ)) {
            return false;
        }

        NpcbStuck[npc_id] <- {
            x = position.x,
            y = position.y,
            z = position.z,
            at = getTickCount(),
        };

        return npcbFinish(this, false, "zablokowany");
    }
}
