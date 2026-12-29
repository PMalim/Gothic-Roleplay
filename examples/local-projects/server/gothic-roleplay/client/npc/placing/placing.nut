// Orders of the editor page. Numbers come from a page, so they go through npcbCamNum.
function npcbPlaceShape(kind, model, pitch, roll, scale, count, spread) {
    local place = NpcbPlace;
    place.kind = npcbCamNum(kind).tointeger();
    place.model = model.tostring();
    place.pitch = npcbCamNum(pitch);
    place.roll = npcbCamNum(roll);
    place.scale = npcbCamNum(scale);
    place.count = npcbCamNum(count).tointeger();
    place.spread = npcbCamNum(spread);

    if (place.mode != 0) {
        npcbGhostShow();
    }
}

// id: an object of the world that is carried to another place; empty: a new one. yaw below zero: as before.
function npcbPlaceStart(what, id, yaw) {
    if (!NpcbCam.on) {
        return;
    }

    npcbPlaceStop();
    NpcbPlace.what = what.tostring();
    NpcbPlace.mode = NPCB_PLACE_FOLLOW;
    NpcbPlace.isKnown = false;
    NpcbPlace.cursor = null;
    NpcbPlace.lift = 0.0;
    if (npcbCamNum(yaw) >= 0.0) {
        NpcbPlace.yaw = npcbPlaceAngle(npcbCamNum(yaw));
    }

    if (id != "") {
        builtHide(id);
    }

    npcbGhostShow();
}

// id: the object of the world that the preview stands for; empty: none.
function npcbPlaceHold(what, id, x, y, z, yaw) {
    if (!NpcbCam.on) {
        return;
    }

    npcbPlaceStop();
    local place = NpcbPlace;
    place.what = what.tostring();
    place.mode = NPCB_PLACE_HOLD;
    place.x = npcbCamNum(x);
    place.y = npcbCamNum(y);
    place.z = npcbCamNum(z);
    place.yaw = npcbPlaceAngle(npcbCamNum(yaw));
    place.lift = 0.0;
    place.isKnown = true;

    if (id != "") {
        builtHide(id);
    }

    npcbGhostShow();
    // The page knows the middle of the object, here counts the ground under it.
    place.y -= place.bottom;
}

function npcbPlaceStop() {
    npcbGhostHide();
    NpcbPlace.mode = 0;
    NpcbPlace.isGrabbed = false;
    NpcbPlace.isHot = false;
    if (Built.hidden != null) {
        builtHide(null);
    }
}

// The cursor moves; also while the button is held.
function npcbPlaceMove(nx, ny) {
    local place = NpcbPlace;
    if (place.mode == 0) {
        return;
    }

    local x = npcbCamNum(nx);
    local y = npcbCamNum(ny);

    if (place.isGrabbed) {
        npcbPlaceDrag(x, y);
        return;
    }

    if (place.mode == NPCB_PLACE_HOLD) {
        npcbPlaceHot(npcbRingIsNear(x, y));
        return;
    }

    place.cursor = { x = x, y = y };
    npcbPlaceUnderCursor();
}

// Also when only the camera moves: the preview stays under the cursor instead of staying behind.
function npcbPlaceUnderCursor() {
    local place = NpcbPlace;
    if (place.mode != NPCB_PLACE_FOLLOW || place.isGrabbed || place.cursor == null) {
        return;
    }

    local point = npcbPlaceTrace(npcbCamRay(place.cursor.x, place.cursor.y));
    place.isKnown = point != null;
    if (point != null) {
        place.x = point.x;
        place.y = point.y;
        place.z = point.z;
    }
}

function npcbPlaceHot(isHot) {
    if (NpcbPlace.isHot == isHot) {
        return;
    }

    NpcbPlace.isHot = isHot;
    NpcbEditor.browser.call("bteRing", isHot);
}

function npcbPlaceDrag(x, y) {
    local place = NpcbPlace;
    local angle = npcbPlaceAngleTo(x, y);
    if (angle == null) {
        return;
    }

    place.isTurned = true;
    // A new object looks at the cursor, a held one turns as far as the ring was dragged.
    place.yaw = npcbPlaceAngle(place.mode == NPCB_PLACE_FOLLOW ? angle : place.grabYaw + angle - place.grabAngle);
}

function npcbPlaceGrab(nx, ny) {
    local place = NpcbPlace;
    if (place.mode == 0) {
        return;
    }

    npcbPlaceMove(nx, ny);
    if (!place.isKnown) {
        return;
    }

    local angle = npcbPlaceAngleTo(npcbCamNum(nx), npcbCamNum(ny));
    place.isGrabbed = true;
    place.isTurned = false;
    place.grabYaw = place.yaw;
    place.grabAngle = angle == null ? place.yaw : angle;
}

function npcbPlaceDrop() {
    local place = NpcbPlace;
    if (!place.isGrabbed) {
        return;
    }

    place.isGrabbed = false;
    if (place.mode == NPCB_PLACE_FOLLOW || place.isTurned) {
        npcbPlaceReport();
    }
}

function npcbPlaceTurn(degrees) {
    if (NpcbPlace.mode == 0) {
        return;
    }

    NpcbPlace.yaw = npcbPlaceAngle(NpcbPlace.yaw + npcbCamNum(degrees));
    npcbPlaceReportHeld();
}

function npcbPlaceLift(distance) {
    if (NpcbPlace.mode == 0) {
        return;
    }

    NpcbPlace.lift += npcbCamNum(distance);
    npcbPlaceReportHeld();
}

function npcbPlaceReportHeld() {
    if (NpcbPlace.mode == NPCB_PLACE_HOLD) {
        npcbPlaceReport();
    }
}

function npcbPlaceReport() {
    local place = NpcbPlace;
    local above = place.kind == NPCB_PLACE_ANIMAL ? 100.0 : place.bottom;
    NpcbEditor.browser.call(
        "bteScenePlace",
        place.what,
        format("%.1f,%.1f,%.1f,%.1f", place.x, place.y + place.lift + above, place.z, place.yaw)
    );
}

function npcbPlaceRender() {
    if (NpcbPlace.mode == 0) {
        return;
    }

    npcbGhostUpdate();
    npcbRingDraw();
}
