// NPCs close enough to show texts above them.
function npcbViewClear() {
    foreach (overlay in NpcbView.overlays) {
        overlay.destroy();
    }

    NpcbView.overlays.clear();
    NpcbView.infos.clear();
}

function npcbDescribeAction(action, now) {
    if (action == null || action.motion == null) {
        return "";
    }

    if (action.finished) {
        return now - action.finishedAt < 1500 ? action.kind + ": " + action.why : "";
    }

    return action.kind + " " + format("%.1f", action.motion.elapsed() / 1000.0) + " s";
}

function npcbHeroDistance(npc) {
    if (!isPlayerCreated(npc) || !isPlayerCreated(heroId)) {
        return 1000000.0;
    }

    local position = getPlayerPosition(npc);
    local hero = getPlayerPosition(heroId);

    if (position == null || hero == null) {
        return 1000000.0;
    }

    return getDistance3d(position.x, position.y, position.z, hero.x, hero.y, hero.z);
}

function npcbViewWatched() {
    if (!NpcbView.enabled || NpcbCam.on) {
        return -1;
    }

    local screen = getResolution();
    local best = -1;
    local bestOffset = screen.x / 4.0;

    foreach (npc, entry in NpcbView.infos) {
        if (npcbHeroDistance(npc) > NpcbView.range) {
            continue;
        }

        local position = getPlayerPosition(npc);
        local at = Camera.project(position.x, position.y, position.z);

        if (at == null) {
            continue;
        }

        local dx = at.x - screen.x / 2.0;
        local dy = at.y - screen.y / 2.0;
        local offset = sqrt(dx * dx + dy * dy);

        if (offset < bestOffset) {
            best = npc;
            bestOffset = offset;
        }
    }

    return best;
}

function npcbViewSpeakers() {
    local near = [];
    foreach (npc, said in NpcbView.speech) {
        if (NpcbCam.on) {
            if (npc == NpcbCam.selected) {
                near.append({ npc = npc, distance = 0.0 });
            }

            continue;
        }

        local distance = npcbHeroDistance(npc);
        if (distance <= NpcbView.speechRange) {
            near.append({ npc = npc, distance = distance });
        }
    }

    near.sort(@(a, b) a.distance <=> b.distance);
    if (near.len() > NpcbView.speakers) {
        near.resize(NpcbView.speakers);
    }

    local result = {};
    foreach (item in near) {
        result[item.npc] <- true;
    }

    return result;
}
