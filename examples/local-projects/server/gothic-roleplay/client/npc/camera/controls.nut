// Looking around, zooming and moving the editor camera.
function npcbCamLook(dx, dy) {
    if (!NpcbCam.on) {
        return;
    }

    NpcbCam.goalPitch = null;
    NpcbCam.yaw += npcbCamNum(dx) * NpcbCam.look;
    NpcbCam.pitch += npcbCamNum(dy) * NpcbCam.look;
    npcbCamClamp();
}

function npcbCamZoom(steps) {
    if (!NpcbCam.on) {
        return;
    }

    local camera = NpcbCam;
    local amount = npcbCamNum(steps);

    if (camera.known != null) {
        camera.dist *= amount > 0 ? 0.85 : 1.18;
        if (camera.dist < 150.0) {
            camera.dist = 150.0;
        }

        if (camera.dist > 2500.0) {
            camera.dist = 2500.0;
        }

        return;
    }

    local direction = npcbCamDirection(camera.yaw, camera.pitch);
    local move = amount > 0 ? 200.0 : -200.0;
    camera.x += direction.x * move;
    camera.y += direction.y * move;
    camera.z += direction.z * move;
}

function npcbCamInput(keys, typing) {
    NpcbCam.keys = npcbCamNum(keys).tointeger();
    NpcbCam.typing = npcbCamNum(typing) != 0.0;
}

function npcbCamScene(left, top, right, bottom) {
    NpcbCam.left = npcbCamNum(left);
    NpcbCam.top = npcbCamNum(top);
    NpcbCam.right = npcbCamNum(right);
    NpcbCam.bottom = npcbCamNum(bottom);
}

function npcbCamNpcs(ids, selected) {
    local list = [];
    foreach (part in split(ids.tostring(), ",")) {
        list.append(part.tointeger());
    }

    NpcbCam.npcs = list;
    NpcbCam.selected = npcbCamNum(selected).tointeger();
}
