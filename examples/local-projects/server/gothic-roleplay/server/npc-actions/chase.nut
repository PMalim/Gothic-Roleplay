// Order: run after a character.
class BtChaseAction extends NpcAction {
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

    function onSerialize(packet) {
        packet.writeInt16(target);
        packet.writeFloat(distance);
        packet.writeUInt8(flags);
        packet.writeUInt16(timeout);
    }

    function onFinished(npc_id, result) {}
}

function npcbChase(npc_id, target_id, distance, flags, timeout) {
    // Carry the run into the werewolf's long-range melee attack.
    if ((flags & 1) == 0 && distance == 395 && getPlayerInstance(npc_id) == "LAB_WEREWOLF") {
        flags = flags | 8;
    }
    return pushNpcAction(npc_id, BtChaseAction(target_id, distance.tofloat(), flags, timeout));
}
