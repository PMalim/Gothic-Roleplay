// Whether this client leads the NPC, and the height of the ground.
function npcbHosts(npc) {
    try {
        return isNpcHosted(npc);
    } catch (error) {
        return true;
    }
}

function npcbGroundY(x, top, z, depth) {
    try {
        local hit = GameWorld.traceRayFirstHit(
            Vec3(x, top, z),
            Vec3(0.0, -depth, 0.0),
            TRACERAY_STAT_POLY | TRACERAY_POLY_IGNORE_TRANSP
        );

        if (hit != null) {
            return hit.intersect.y;
        }
    } catch (error) {}

    return null;
}
