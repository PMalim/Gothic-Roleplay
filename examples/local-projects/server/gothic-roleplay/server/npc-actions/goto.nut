// Order: walk or run to a point.
class BtGotoAction extends NpcAction {
    x = 0.0;
    y = 0.0;
    z = 0.0;
    distance = 100.0;
    flags = 0;
    timeout = 20000;

    constructor(x, y, z, distance, flags, timeout) {
        this.x = x;
        this.y = y;
        this.z = z;
        this.distance = distance;
        this.flags = flags;
        this.timeout = timeout;
    }

    function onSerialize(packet) {
        packet.writeFloat(x);
        packet.writeFloat(y);
        packet.writeFloat(z);
        packet.writeFloat(distance);
        packet.writeUInt8(flags);
        packet.writeInt32(timeout);
    }

    function onFinished(npc_id, result) {}
}

function npcbGoto(npc_id, x, y, z, distance, flags, timeout) {
    return pushNpcAction(
        npc_id,
        BtGotoAction(x.tofloat(), y.tofloat(), z.tofloat(), distance.tofloat(), flags, timeout)
    );
}
