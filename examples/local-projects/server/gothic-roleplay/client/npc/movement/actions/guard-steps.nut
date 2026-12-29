// Numbers of the guard and checking whether a step is safe.
NpcbGuardAi <- {
    turnRate = 540.0,
    danger = 320.0,
    facing = 75.0,
    sameSwing = 700,
    reactMin = 80,
    reactSpread = 160,
    probe = 150.0,
    drop = 120.0,
    probeEvery = 120,
    back = 190.0,
    dodgeMillis = 1000,
    parryMillis = 600,
    startMillis = 150,
};

function npcbAngleDiff(wanted, current) {
    local diff = wanted - current;
    while (diff > 180.0) {
        diff -= 360.0;
    }

    while (diff < -180.0) {
        diff += 360.0;
    }

    return diff;
}

// Neither a wall nor an edge in that direction.
function npcbStepIsSafe(position, dx, dz, length) {
    local x = position.x + dx * length;
    local z = position.z + dz * length;
    if (!npcbClearBetween(position.x, position.y, position.z, x, position.y, z)) {
        return false;
    }

    local here = npcbGroundY(position.x, position.y + 20.0, position.z, 400.0);
    local there = npcbGroundY(x, position.y + 100.0, z, 600.0);
    return here != null && there != null && fabs(here - there) <= NpcbGuardAi.drop;
}
