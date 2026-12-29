// Order: run away from a point.
class BtFleeAction extends NpcAction {
    x = 0.0;
    y = 0.0;
    z = 0.0;
    distance = 2500.0;
    timeout = 10000;

    constructor(x, y, z, distance, timeout) {
        this.x = x;
        this.y = y;
        this.z = z;
        this.distance = distance;
        this.timeout = timeout;
    }

    function onSerialize(packet) {
        packet.writeFloat(x);
        packet.writeFloat(y);
        packet.writeFloat(z);
        packet.writeFloat(distance);
        packet.writeUInt16(timeout);
    }

    function onFinished(npc_id, result) {}
}

function npcbFlee(npc_id, x, y, z, distance, timeout) {
    return pushNpcAction(
        npc_id,
        BtFleeAction(x.tofloat(), y.tofloat(), z.tofloat(), distance.tofloat(), timeout)
    );
}
