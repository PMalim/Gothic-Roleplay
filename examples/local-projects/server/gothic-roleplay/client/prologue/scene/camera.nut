// Points and smooth moves of the camera.
PrologueLowest <- 45.0;

// Looks from one point at another. Never from under the ground.
function prologueLook(from, to) {
    local ground = npcbGroundY(from.x, from.y + 250.0, from.z, 700.0);
    local y = ground != null ? uiMax(from.y, ground + PrologueLowest) : from.y;
    local dx = to.x - from.x;
    local dz = to.z - from.z;
    local climb = atan2(to.y - y, sqrt(dx * dx + dz * dz)) * 180.0 / PI;
    Camera.setPosition(from.x, y, from.z);
    Camera.setRotation(-climb, prologueYaw(dx, dz), 0.0);
}

function prologueBlend(a, b, part) {
    return { x = a.x + (b.x - a.x) * part, y = a.y + (b.y - a.y) * part, z = a.z + (b.z - a.z) * part };
}

function prologuePoint(x, y, z) {
    return { x = x, y = y, z = z };
}

// Starts and ends slowly.
function prologueEase(part) {
    local t = uiClamp(part, 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
