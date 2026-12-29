// The place in the world under a point of the screen.
function npcbCamRay(nx, ny) {
    local camera = NpcbCam;
    local resolution = getResolution();

    try {
        local point = Camera.backProject(
            (nx * resolution.x).tointeger(),
            (ny * resolution.y).tointeger(),
            100.0
        );
        local x = point.x - camera.x;
        local y = point.y - camera.y;
        local z = point.z - camera.z;
        local length = sqrt(x * x + y * y + z * z);

        if (length > 1.0) {
            return { x = x / length, y = y / length, z = z / length };
        }
    } catch (error) {}

    return npcbCamDirection(camera.yaw, camera.pitch);
}

function npcbPlaceTrace(ray) {
    try {
        local hit = GameWorld.traceRayFirstHit(
            Vec3(NpcbCam.x, NpcbCam.y, NpcbCam.z),
            Vec3(ray.x * NPCB_PLACE_REACH, ray.y * NPCB_PLACE_REACH, ray.z * NPCB_PLACE_REACH),
            NpcbCam.rayFlags | TRACERAY_VOB_IGNORE_CHARACTER | TRACERAY_VOB_IGNORE_PROJECTILES
        );

        return hit == null ? null : hit.intersect;
    } catch (error) {
        return null;
    }
}

// The angle from the object to the cursor on the level of the object; null: too close to it or above the horizon.
function npcbPlaceAngleTo(nx, ny) {
    local ray = npcbCamRay(nx, ny);
    local level = NpcbPlace.y + NpcbPlace.lift;

    if (fabs(ray.y) < 0.01) {
        return null;
    }

    local distance = (level - NpcbCam.y) / ray.y;
    if (distance <= 0.0) {
        return null;
    }

    local dx = NpcbCam.x + ray.x * distance - NpcbPlace.x;
    local dz = NpcbCam.z + ray.z * distance - NpcbPlace.z;

    if (sqrt(dx * dx + dz * dz) < NpcbPlace.radius * 0.4) {
        return null;
    }

    return atan2(dx, dz) * 180.0 / PI;
}

function npcbPlaceAngle(angle) {
    while (angle >= 360.0) {
        angle -= 360.0;
    }

    while (angle < 0.0) {
        angle += 360.0;
    }

    return angle;
}
