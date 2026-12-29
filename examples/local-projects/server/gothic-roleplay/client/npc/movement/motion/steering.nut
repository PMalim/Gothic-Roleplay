// Turning smoothly and running past an obstacle.
// Used in fights instead of a hop: keep running, but past the obstacle, on alternating sides.
function NpcbMotion::stepAround(position, x, z) {
    local now = getTickCount();

    if (now < detourUntil) {
        local dx = x - position.x;
        local dz = z - position.z;
        local radians = NpcbAi.detourAngle * (detours % 2 == 1 ? 1.0 : -1.0) * PI / 180.0;
        local cosine = cos(radians);
        local sine = sin(radians);

        stuck = 0;
        return stepTo(
            position,
            position.x + dx * cosine - dz * sine,
            position.z + dx * sine + dz * cosine
        );
    }

    if (stepTo(position, x, z)) {
        return true;
    }

    if (detours >= NpcbAi.detourTries) {
        return false;
    }

    detours++;
    detourUntil = now + NpcbAi.detourMillis;
    return true;
}

function NpcbMotion::steer(wanted) {
    if (!turning) {
        return wanted;
    }

    local now = getTickCount();
    local diff = wanted - heading;

    while (diff > 180.0) {
        diff -= 360.0;
    }

    while (diff < -180.0) {
        diff += 360.0;
    }

    local limit =
        NpcbAi.turnRate
        * (fabs(diff) > 70.0 ? 2.0 : 1.0)
        * (now - headingAt)
        / 1000.0;

    if (diff > limit) {
        diff = limit;
    } else if (diff < -limit) {
        diff = -limit;
    }

    heading += diff;
    headingAt = now;
    return heading;
}
