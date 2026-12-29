// Which NPC is under a point of the screen, and whether anything covers it.
function npcbCamAt(nx, ny) {
    local resolution = getResolution();
    local sx = nx * resolution.x;
    local sy = ny * resolution.y;
    local best = -1;
    local bestDistance = 6000.0;

    foreach (id in NpcbCam.npcs) {
        local position = npcbCamSpot(id);
        if (position == null) {
            continue;
        }

        local distance = getDistance3d(
            NpcbCam.x,
            NpcbCam.y,
            NpcbCam.z,
            position.x,
            position.y,
            position.z
        );

        if (distance >= bestDistance) {
            continue;
        }

        local head = Camera.project(position.x, position.y + 100.0, position.z);
        local feet = Camera.project(position.x, position.y - 90.0, position.z);

        if (head == null || feet == null) {
            continue;
        }

        local height = fabs((feet.y - head.y).tofloat());
        local half = height * 0.35;

        if (half < 16.0) {
            half = 16.0;
        }

        local middle = (head.x + feet.x) / 2.0;
        local upper = (head.y < feet.y ? head.y : feet.y) - 8.0;
        local lower = (head.y < feet.y ? feet.y : head.y) + 8.0;

        if (sx < middle - half || sx > middle + half || sy < upper || sy > lower) {
            continue;
        }

        best = id;
        bestDistance = distance;
    }

    return best;
}

function npcbCamSees(px, py) {
    if (!NpcbCam.on) {
        return true;
    }

    local resolution = getResolution();
    local nx = px.tofloat() / resolution.x;
    local ny = py.tofloat() / resolution.y;
    return nx > NpcbCam.left && nx < NpcbCam.right && ny > NpcbCam.top && ny < NpcbCam.bottom;
}
