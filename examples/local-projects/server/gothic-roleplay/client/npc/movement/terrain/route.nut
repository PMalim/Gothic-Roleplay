// Whether the way is clear, and points around an obstacle.
function npcbClearBetween(ax, ay, az, bx, by, bz) {
    try {
        local hit = GameWorld.traceRayFirstHit(
            Vec3(ax, ay + NpcbAi.eye, az),
            Vec3(bx - ax, by - ay, bz - az),
            NpcbAi.rayFlags
        );

        return hit == null;
    } catch (error) {
        return false;
    }
}

function npcbRoute(from, x, y, z) {
    local start = null;
    local end = null;

    try {
        start = getNearestWaypoint(from.x.tointeger(), from.y.tointeger(), from.z.tointeger());
        end = getNearestWaypoint(x.tointeger(), y.tointeger(), z.tointeger());
    } catch (error) {
        return null;
    }

    if (start == null || end == null || !("name" in start) || !("name" in end)) {
        return null;
    }

    local points = [];
    if (start.name != end.name) {
        local names = null;
        try {
            names = Way(start.name, end.name).getWaypoints();
        } catch (error) {
            return null;
        }

        if (names == null || names.len() == 0) {
            return null;
        }

        foreach (i, name in names) {
            if (i >= NpcbAi.maxRoute) {
                break;
            }

            local point = getWaypoint(name);
            if (point != null) {
                points.extend([point.x.tofloat(), point.y.tofloat(), point.z.tofloat()]);
            }
        }
    }

    points.extend([x.tofloat(), y.tofloat(), z.tofloat()]);
    return points;
}
