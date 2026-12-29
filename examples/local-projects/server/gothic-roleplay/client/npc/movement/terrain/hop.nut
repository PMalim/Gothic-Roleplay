// Looks for a place behind an obstacle to hop to.
function npcbHopLanding(position, ux, uz) {
    local stand = { x = position.x, y = position.y, z = position.z };
    local ground = npcbGroundY(position.x, position.y + 20.0, position.z, 400.0);

    if (ground == null) {
        return stand;
    }

    local lift = position.y - ground;
    if (lift < 0.0 || lift > 250.0) {
        return stand;
    }

    local length = NpcbAi.hopForward;
    local origin = Vec3(position.x, ground + NpcbAi.hopWall, position.z);
    local top = ground + NpcbAi.hopClimb + 20.0;
    local depth = NpcbAi.hopClimb + NpcbAi.hopDrop + 40.0;

    foreach (degrees in [0, 45, -45, 90, -90]) {
        local radians = degrees * PI / 180.0;
        local cosine = cos(radians);
        local sine = sin(radians);
        local dx = ux * cosine - uz * sine;
        local dz = ux * sine + uz * cosine;
        local blocked = true;

        try {
            local wall = GameWorld.traceRayFirstHit(
                origin,
                Vec3(dx * (length + 40.0), 0.0, dz * (length + 40.0)),
                NpcbAi.rayFlags
            );

            blocked = wall != null;
        } catch (error) {}

        if (blocked) {
            continue;
        }

        local x = position.x + dx * length;
        local z = position.z + dz * length;
        local landing = npcbGroundY(x, top, z, depth);

        if (
            landing == null
            || landing - ground > NpcbAi.hopClimb
            || ground - landing > NpcbAi.hopDrop
        ) {
            continue;
        }

        return { x = x, y = landing + lift, z = z };
    }

    return stand;
}

function npcbHopStart(motion, position, ux, uz) {
    local npc = motion.npc;
    if (!npcbHosts(npc)) {
        return false;
    }

    local now = getTickCount();
    local last = (npc in NpcbHop) ? NpcbHop[npc] : null;

    if (
        last != null
        && (now - last.at > NpcbAi.hopForget
            || getDistance2d(position.x, position.z, last.x, last.z) > NpcbAi.hopRadius)
    ) {
        last = null;
    }

    if (last != null && last.count >= NpcbAi.hopTries) {
        return false;
    }

    local to = npcbHopLanding(position, ux, uz);

    NpcbHop[npc] <- {
        x = position.x,
        z = position.z,
        at = now,
        count = last == null ? 1 : last.count + 1,
    };

    motion.hop = {
        fromX = position.x,
        fromY = position.y,
        fromZ = position.z,
        toX = to.x,
        toY = to.y,
        toZ = to.z,
        start = now,
    };

    return true;
}
