// A placed object under a point of the screen.
NPCB_PICK_SMALLEST <- 25.0;

// Distance to the box along the ray; null: beside it or the camera stands inside.
function npcbRayBox(ray, box) {
    local from = [NpcbCam.x, NpcbCam.y, NpcbCam.z];
    local along = [ray.x, ray.y, ray.z];
    local near = 0.0;
    local far = NPCB_PLACE_REACH;

    for (local axis = 0; axis < 3; axis++) {
        if (fabs(along[axis]) < 0.00001) {
            if (from[axis] < box.low[axis] || from[axis] > box.high[axis]) {
                return null;
            }

            continue;
        }

        local first = (box.low[axis] - from[axis]) / along[axis];
        local second = (box.high[axis] - from[axis]) / along[axis];

        if (first > second) {
            local swap = first;
            first = second;
            second = swap;
        }

        near = first > near ? first : near;
        far = second < far ? second : far;
    }

    return near > far || near <= 0.0 ? null : near;
}

// Small things and effects are easier to hit than they are big.
function npcbBuiltBox(id) {
    local thing = Built.things[id];
    local low = [thing.x - NPCB_PICK_SMALLEST, thing.y - NPCB_PICK_SMALLEST, thing.z - NPCB_PICK_SMALLEST];
    local high = [thing.x + NPCB_PICK_SMALLEST, thing.y + NPCB_PICK_SMALLEST, thing.z + NPCB_PICK_SMALLEST];

    if (thing.kind != BUILT_EFFECT) {
        local box = Built.vobs[id].bbox3dWorld;
        low = [box.mins.x, box.mins.y, box.mins.z];
        high = [box.maxs.x, box.maxs.y, box.maxs.z];
    }

    return { low = low, high = high };
}

function npcbBuiltPick(nx, ny) {
    if (!NpcbCam.on) {
        return;
    }

    local ray = npcbCamRay(npcbCamNum(nx), npcbCamNum(ny));
    local best = "";
    local bestDistance = NPCB_PLACE_REACH;

    foreach (id, vob in Built.vobs) {
        if (!(id in Built.things)) {
            continue;
        }

        local distance = npcbRayBox(ray, npcbBuiltBox(id));
        if (distance != null && distance < bestDistance) {
            best = id;
            bestDistance = distance;
        }
    }

    NpcbEditor.browser.call("bteBuiltPick", best);
}
