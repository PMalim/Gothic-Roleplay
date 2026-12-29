// Every frame: whose texts are visible.
addEventHandler("onRender", function() {
    local now = getTickCount();
    local drop = [];

    foreach (npc, entry in NpcbView.infos) {
        if (now - entry.at > NpcbView.stale) {
            drop.append(npc);
        }
    }

    foreach (npc in drop) {
        delete NpcbView.infos[npc];
    }

    drop.clear();
    foreach (npc, action in NpcbActions) {
        if (!isPlayerCreated(npc)) {
            drop.append(npc);
        }
    }

    foreach (npc in drop) {
        delete NpcbActions[npc];
    }

    drop.clear();
    foreach (npc, said in NpcbView.speech) {
        if (now > said.until || !isPlayerCreated(npc)) {
            drop.append(npc);
        }
    }

    foreach (npc in drop) {
        delete NpcbView.speech[npc];
    }

    local drawn = {};
    local watched = npcbViewWatched();
    local speakers = npcbViewSpeakers();

    if (watched >= 0 && npcbDraw(watched, now, true, watched in speakers)) {
        drawn[watched] <- true;
    }

    foreach (npc, speaking in speakers) {
        if (!(npc in drawn) && npcbDraw(npc, now, false, true)) {
            drawn[npc] <- true;
        }
    }

    drop.clear();
    foreach (npc, overlay in NpcbView.overlays) {
        if (!(npc in drawn)) {
            drop.append(npc);
        }
    }

    foreach (npc in drop) {
        NpcbView.overlays[npc].destroy();
        delete NpcbView.overlays[npc];
    }
});
