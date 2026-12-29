// Draws the routes of NPCs on the ground.
function npcbRouteDraw(npc, action, now) {
    if (npc in NpcbStuck && now - NpcbStuck[npc].at < 10000) {
        local stuck = NpcbStuck[npc];

        drawLine3d(
            stuck.x - 40.0,
            stuck.y,
            stuck.z - 40.0,
            stuck.x + 40.0,
            stuck.y,
            stuck.z + 40.0,
            255,
            50,
            50,
            false
        );

        drawLine3d(
            stuck.x - 40.0,
            stuck.y,
            stuck.z + 40.0,
            stuck.x + 40.0,
            stuck.y,
            stuck.z - 40.0,
            255,
            50,
            50,
            false
        );
    }

    if (!(action instanceof BtFollowAction) || action.finished || !isPlayerCreated(npc)) {
        return;
    }

    local position = getPlayerPosition(npc);
    if (position == null) {
        return;
    }

    local x = position.x;
    local y = position.y - 70.0;
    local z = position.z;

    for (local offset = action.index * 4; offset < action.points.len(); offset += 4) {
        local px = action.points[offset];
        local py = action.points[offset + 1] + 20.0;
        local pz = action.points[offset + 2];
        drawLine3d(x, y, z, px, py, pz, 80, 190, 255, true);
        drawLine3d(px, py, pz, px, py + 40.0, pz, 80, 190, 255, true);
        x = px;
        y = py;
        z = pz;
    }
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (NpcbNavView.on) {
        foreach (npc, action in NpcbActions) {
            npcbRouteDraw(npc, action, now);
        }

        return;
    }

    local npc = NpcbCam.on ? NpcbCam.selected : npcbViewWatched();
    if (npc >= 0 && npc in NpcbActions) {
        npcbRouteDraw(npc, NpcbActions[npc], now);
    }
});
