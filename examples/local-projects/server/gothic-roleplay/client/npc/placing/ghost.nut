// The preview: an object that nobody walks into, or for an animal a creature that only this player sees.
function npcbGhostShow() {
    npcbGhostHide();
    local place = NpcbPlace;
    if (place.model == "") {
        return;
    }

    // The animals themselves stand around a held place.
    if (place.kind == NPCB_PLACE_ANIMAL && place.mode == NPCB_PLACE_HOLD) {
        place.radius = 90.0;
        place.bottom = 0.0;
        return;
    }

    try {
        if (place.kind == NPCB_PLACE_ANIMAL) {
            place.ghost = createNpc("");
            spawnNpc(place.ghost, place.model);
            setPlayerCollision(place.ghost, false);
            enablePlayerInterpolation(place.ghost, false);
            setPlayerVisualAlpha(place.ghost, NPCB_PLACE_ALPHA);
            place.radius = 90.0;
            place.bottom = 0.0;
        } else {
            place.ghost = Vob(place.model);
            place.ghost.addToWorld();
            place.ghost.ignoredByTraceRay = true;
            place.ghost.cdStatic = false;
            place.ghost.cdDynamic = false;

            if (place.kind == BUILT_EFFECT) {
                builtKeepEffect(place.ghost);
            } else if (place.mode == NPCB_PLACE_FOLLOW) {
                place.ghost.visualAlpha = NPCB_PLACE_ALPHA;
            }

            npcbGhostMeasure();
        }
    } catch (error) {
        print("[editor] preview of " + place.model + ": " + error);
    }
}

function npcbGhostHide() {
    local ghost = NpcbPlace.ghost;
    NpcbPlace.ghost = null;
    if (ghost == null) {
        return;
    }

    if (typeof ghost == "integer") {
        destroyNpc(ghost);
    } else {
        builtRemove(ghost);
    }
}

// How far the model reaches below its own middle, so that it stands on the ground and not in it, and how wide it is.
function npcbGhostMeasure() {
    local place = NpcbPlace;
    place.bottom = 0.0;
    place.radius = 60.0;

    if (place.kind == BUILT_EFFECT) {
        return;
    }

    builtPlace(place.ghost, npcbPlaceThing(0.0));
    local box = place.ghost.bbox3dWorld;
    local wide = box.maxs.x - box.mins.x;
    local deep = box.maxs.z - box.mins.z;
    place.bottom = place.ghost.getPosition().y - box.mins.y;
    place.radius = sqrt(wide * wide + deep * deep) / 2.0 + 20.0;

    if (place.radius < 45.0) {
        place.radius = 45.0;
    }
}

function npcbPlaceThing(bottom) {
    local place = NpcbPlace;
    return {
        x = place.x,
        y = place.y + place.lift + bottom,
        z = place.z,
        yaw = place.yaw,
        pitch = place.pitch,
        roll = place.roll,
        scale = place.scale,
    };
}

function npcbGhostUpdate() {
    local place = NpcbPlace;
    if (place.ghost == null) {
        return;
    }

    if (place.kind != NPCB_PLACE_ANIMAL) {
        builtPlace(place.ghost, npcbPlaceThing(place.bottom));
        return;
    }

    setPlayerPosition(place.ghost, place.x, place.y + 100.0, place.z);
    setPlayerAngle(place.ghost, place.yaw, false);
    setPlayerOnFloor(place.ghost);
}
