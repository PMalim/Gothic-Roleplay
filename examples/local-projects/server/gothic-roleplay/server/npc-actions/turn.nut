// Order: turn to a point.
class BtTurnAction extends NpcAction {
    x = 0.0;
    z = 0.0;

    constructor(x, z) {
        this.x = x;
        this.z = z;
    }

    function onSerialize(packet) {
        packet.writeFloat(x);
        packet.writeFloat(z);
    }

    function onFinished(npc_id, result) {}
}

function npcbTurn(npc_id, x, z) {
    return pushNpcAction(npc_id, BtTurnAction(x.tofloat(), z.tofloat()));
}
