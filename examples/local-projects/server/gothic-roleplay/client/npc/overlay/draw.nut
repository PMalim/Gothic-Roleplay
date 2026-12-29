// Draws the texts above one NPC.
function npcbDraw(npc, now, watched, speaks) {
    if (!isPlayerCreated(npc)) {
        return false;
    }

    local position = getPlayerPosition(npc);
    if (position == null) {
        return false;
    }

    local entry = watched && (npc in NpcbView.infos) ? NpcbView.infos[npc] : null;
    local said = speaks && (npc in NpcbView.speech) ? NpcbView.speech[npc] : null;

    if (entry == null && said == null) {
        return false;
    }

    if (!(npc in NpcbView.overlays)) {
        NpcbView.overlays[npc] <- NpcbOverlay(npc);
    }

    local overlay = NpcbView.overlays[npc];
    overlay.place(position.x, position.y + (entry != null ? NpcbView.head : overlay.top), position.z);
    overlay.speech.say(said != null ? said.text : "", npcbSpeechZoom(npc));

    if (entry != null) {
        local info = entry.info;
        overlay.line(0, info.title, info.color.r, info.color.g, info.color.b);
        overlay.line(1, info.path, 200, 200, 200);
        overlay.line(2, info.state, 255, 220, 140);
        local action = (npc in NpcbActions) ? NpcbActions[npc] : null;
        local moving = npcbDescribeAction(action, now);
        overlay.line(3, info.needs + (moving != "" ? "  [" + moving + "]" : ""), 150, 200, 255);

        if (action != null && !action.finished && action.motion != null) {
            drawLine3d(
                position.x,
                position.y - 80.0,
                position.z,
                action.motion.aimX,
                position.y - 80.0,
                action.motion.aimZ,
                255,
                170,
                70,
                true
            );
        }
    } else {
        for (local i = 0; i < NpcbView.lines; i++) {
            overlay.line(i, "", 255, 255, 255);
        }
    }

    return true;
}
