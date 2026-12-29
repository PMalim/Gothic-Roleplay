// The ring around the object: an arrow shows its front, dragging the ring turns it.
NPCB_RING_PARTS <- 48;
NPCB_RING_REACH <- 16.0;

function npcbRingPoint(angle, radius) {
    local radians = angle * PI / 180.0;
    return {
        x = NpcbPlace.x + sin(radians) * radius,
        y = NpcbPlace.y + NpcbPlace.lift + 4.0,
        z = NpcbPlace.z + cos(radians) * radius,
    };
}

function npcbRingLine(from, to, color) {
    drawLine3d(from.x, from.y, from.z, to.x, to.y, to.z, color[0], color[1], color[2], false);
}

function npcbRingCircle(radius, color) {
    local before = npcbRingPoint(0.0, radius);
    for (local i = 1; i <= NPCB_RING_PARTS; i++) {
        local next = npcbRingPoint(i * 360.0 / NPCB_RING_PARTS, radius);
        npcbRingLine(before, next, color);
        before = next;
    }
}

function npcbRingDraw() {
    local place = NpcbPlace;
    if (place.mode == 0 || !place.isKnown) {
        return;
    }

    local radius = place.radius;
    local color = place.isHot || place.isGrabbed ? [255, 255, 255] : [255, 200, 60];
    npcbRingCircle(radius, color);
    npcbRingCircle(radius + 3.0, color);

    for (local angle = 0; angle < 360; angle += 45) {
        npcbRingLine(
            npcbRingPoint(angle.tofloat(), radius - 6.0),
            npcbRingPoint(angle.tofloat(), radius + 6.0),
            color
        );
    }

    npcbRingArrow(radius, color);
    npcbRingGroup();
}

function npcbRingArrow(radius, color) {
    local yaw = NpcbPlace.yaw;
    local tip = npcbRingPoint(yaw, radius + 45.0);
    local left = npcbRingPoint(yaw - 9.0, radius + 12.0);
    local right = npcbRingPoint(yaw + 9.0, radius + 12.0);
    npcbRingLine(npcbRingPoint(yaw, 0.0), tip, color);
    npcbRingLine(tip, left, color);
    npcbRingLine(tip, right, color);
    npcbRingLine(left, right, color);
}

// Where the animals of a group stand (BeastPack.PlaceOf on the server).
function npcbRingGroup() {
    local place = NpcbPlace;
    if (place.count < 2 || place.spread < 1.0) {
        return;
    }

    local color = [235, 235, 235];
    npcbRingCircle(place.spread, color);

    for (local i = 0; i < place.count; i++) {
        local angle = i * 360.0 / place.count;
        npcbRingLine(npcbRingPoint(angle, place.spread - 35.0), npcbRingPoint(angle, place.spread + 35.0), color);
        npcbRingLine(
            npcbRingPoint(angle - 35.0 / place.spread * 57.3, place.spread),
            npcbRingPoint(angle + 35.0 / place.spread * 57.3, place.spread),
            color
        );
    }
}

function npcbRingIsNear(nx, ny) {
    local place = NpcbPlace;
    if (!place.isKnown) {
        return false;
    }

    local resolution = getResolution();
    local sx = nx * resolution.x;
    local sy = ny * resolution.y;

    foreach (radius in [place.radius, place.radius + 30.0]) {
        for (local i = 0; i < NPCB_RING_PARTS; i++) {
            // The arrow sticks out of the ring only at the front.
            local angle = i * 360.0 / NPCB_RING_PARTS;
            if (radius > place.radius && fabs(npcbPlaceAngle(angle - place.yaw + 180.0) - 180.0) > 8.0) {
                continue;
            }

            local point = npcbRingPoint(angle, radius);
            local spot = Camera.project(point.x, point.y, point.z);
            if (spot != null && fabs(spot.x - sx) < NPCB_RING_REACH && fabs(spot.y - sy) < NPCB_RING_REACH) {
                return true;
            }
        }
    }

    return false;
}
