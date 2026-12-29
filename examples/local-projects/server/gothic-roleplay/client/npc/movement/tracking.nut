// Beginning and end of the movement actions.
function npcbTrack(action, npc_id, walk, kind) {
    action.motion = NpcbMotion(npc_id, walk);
    action.kind = kind;
    NpcbActions[npc_id] <- action;
}

function npcbFinish(action, value, reason, keepRunning = false) {
    action.result = value;
    action.why = reason;
    action.finished = true;
    action.finishedAt = getTickCount();

    if (action.motion != null) {
        if (keepRunning && action.motion.ani != null) {
            npcbDelayStand(action.motion);
        } else {
            action.motion.stand();
        }
    }

    return true;
}

function npcbDeinit(action) {
    if (action.finished) {
        return;
    }

    action.finished = true;
    action.finishedAt = getTickCount();
    action.why = "przerwana";

    if (action.motion != null) {
        npcbDelayStand(action.motion);
    }
}

// loop.nut stops a stale run only if no new animation took over.
function npcbDelayStand(motion) {
    motion.land();
    NpcbStand[motion.npc] <- {
        at = getTickCount() + NpcbAi.standDelay,
        motion = motion,
    };
}
