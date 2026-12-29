// Order: walk along a list of points. They come from C# as one text: x,y,z,flags of every point.
class BtFollowAction extends NpcAction {
    distance = 100.0;
    flags = 0;
    timeout = 20000;
    points = null;

    constructor(distance, flags, timeout, points) {
        this.distance = distance;
        this.flags = flags;
        this.timeout = timeout;
        this.points = points;
    }

    function onSerialize(packet) {
        packet.writeFloat(distance);
        packet.writeUInt8(flags);
        packet.writeInt32(timeout);
        packet.writeUInt8(points.len() / 4);

        foreach (value in points) {
            packet.writeFloat(value);
        }
    }

    function onFinished(npc_id, result) {}
}

function npcbFollow(npc_id, distance, flags, timeout, text) {
    local points = [];
    local start = 0;
    local length = text.len();

    while (start < length) {
        local comma = text.find(",", start);
        local end = comma == null ? length : comma;
        points.append(text.slice(start, end).tofloat());
        start = end + 1;
    }

    if (points.len() == 0 || points.len() % 4 != 0 || points.len() > 1000) {
        return -1;
    }

    return pushNpcAction(npc_id, BtFollowAction(distance.tofloat(), flags, timeout, points));
}
