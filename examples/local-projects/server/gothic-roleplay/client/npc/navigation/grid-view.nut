// Preview of the walkable grid around the hero.
NpcbNavView <- {
    on = false,
    patch = null,
    askedAt = 0,
    x = 0.0,
    y = 0.0,
    z = 0.0,
    colors = [[230, 70, 60], [240, 200, 70], [90, 210, 110], [150, 110, 220]],
};

function npcbNavFocus() {
    if (NpcbCam.on) {
        local from = Camera.getPosition();
        local screen = getResolution();
        local to = Camera.backProject(screen.x / 2, screen.y / 2, 1000.0);

        if (from == null || to == null) {
            return null;
        }

        local hit = GameWorld.traceRayNearestHit(
            Vec3(from.x, from.y, from.z),
            Vec3((to.x - from.x) * 5.0, (to.y - from.y) * 5.0, (to.z - from.z) * 5.0),
            TRACERAY_STAT_POLY
        );

        return hit == null ? null : hit.intersect;
    }

    return isPlayerCreated(heroId) ? getPlayerPosition(heroId) : null;
}

addEventHandler("onRender", function() {
    if (!NpcbNavView.on) {
        return;
    }

    local now = getTickCount();
    if (now - NpcbNavView.askedAt > 400) {
        local at = npcbNavFocus();
        if (
            at != null
            && (NpcbNavView.patch == null
                || getDistance3d(at.x, at.y, at.z, NpcbNavView.x, NpcbNavView.y, NpcbNavView.z)
                    > 100.0)
        ) {
            NpcbNavView.askedAt = now;
            NpcbNavView.x = at.x;
            NpcbNavView.y = at.y;
            NpcbNavView.z = at.z;
            CSharpProtocol.send(NavViewRequestMessage(at.x, at.y, at.z));
        }
    }

    local patch = NpcbNavView.patch;
    if (patch == null) {
        return;
    }

    for (local i = 0; i < patch.kind.len(); i++) {
        local color = NpcbNavView.colors[patch.kind[i]];
        local z = patch.z + patch.row[i] * patch.cell;

        drawLine3d(
            patch.x + patch.column[i] * patch.cell,
            patch.from[i] + 8.0,
            z,
            patch.x + (patch.column[i] + patch.length[i]) * patch.cell,
            patch.to[i] + 8.0,
            z,
            color[0],
            color[1],
            color[2],
            true
        );
    }
});

CSharpProtocol.on(NavViewMessage, function(message) {
    NpcbNavView.on = message.enabled;
    NpcbNavView.patch = message.enabled && message.cell > 0 ? message : null;
});
