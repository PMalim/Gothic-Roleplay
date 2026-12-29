// Order: circle in front of an opponent and avoid the strikes.
class BtGuardAction extends NpcAction {
    target = -1;
    distance = 350.0;
    millis = 1000;
    chance = 0;

    constructor(target, distance, millis, chance) {
        this.target = target;
        this.distance = distance;
        this.millis = millis;
        this.chance = chance;
    }

    function onSerialize(packet) {
        packet.writeInt16(target);
        packet.writeFloat(distance);
        packet.writeUInt16(millis);
        packet.writeUInt8(chance);
    }

    function onFinished(npc_id, result) {}
}

function npcbGuard(npc_id, target, distance, millis, chance) {
    return pushNpcAction(npc_id, BtGuardAction(target, distance.tofloat(), millis, chance));
}
