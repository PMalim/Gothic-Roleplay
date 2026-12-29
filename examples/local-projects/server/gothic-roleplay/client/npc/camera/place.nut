// Following an NPC, free flight, and choosing a place on the ground.
function npcbCamFollow(id, x, y, z) {
    if (!NpcbCam.on) {
        return;
    }

    local camera = NpcbCam;
    npcbCamDetach();
    camera.follow = npcbCamNum(id).tointeger();
    camera.known = { x = npcbCamNum(x), y = npcbCamNum(y), z = npcbCamNum(z) };
    local target = npcbCamTarget();
    camera.dist = 450.0;
    local far = getDistance3d(camera.x, camera.y, camera.z, target.x, target.y, target.z) > 3000.0;
    local direction = npcbCamDirection(camera.yaw, camera.pitch);

    if (far) {
        camera.tx = target.x;
        camera.ty = target.y + 30.0;
        camera.tz = target.z;
    } else {
        camera.tx = camera.x + direction.x * camera.dist;
        camera.ty = camera.y + direction.y * camera.dist;
        camera.tz = camera.z + direction.z * camera.dist;
    }

    camera.blend = far ? 1.0 : 0.0;
    camera.goalPitch = camera.pitch < 10.0 ? 15.0 : (camera.pitch > 45.0 ? 35.0 : null);
    npcbCamReport();
}

function npcbCamFree() {
    npcbCamDetach();
}

function npcbCamPlace(what) {
    npcbCamPlaceAt(
        what,
        (NpcbCam.left + NpcbCam.right) / 2.0,
        (NpcbCam.top + NpcbCam.bottom) / 2.0,
        3000.0
    );
}

function npcbCamPlaceAt(what, nx, ny, reach) {
    if (!NpcbCam.on || NpcbEditor.browser == null) {
        return;
    }

    local camera = NpcbCam;
    local direction = npcbCamRay(nx, ny);
    local at = null;

    try {
        local hit = GameWorld.traceRayFirstHit(
            Vec3(camera.x, camera.y, camera.z),
            Vec3(direction.x * reach, direction.y * reach, direction.z * reach),
            camera.rayFlags
        );

        if (hit != null) {
            at = {
                x = hit.intersect.x - direction.x * 40.0,
                y = hit.intersect.y,
                z = hit.intersect.z - direction.z * 40.0,
            };
        } else {
            at = {
                x = camera.x + direction.x * 600.0,
                y = camera.y,
                z = camera.z + direction.z * 600.0,
            };
        }

        local ground = GameWorld.traceRayFirstHit(
            Vec3(at.x, at.y + 150.0, at.z),
            Vec3(0.0, -20000.0, 0.0),
            camera.rayFlags
        );

        if (ground != null) {
            at.y = ground.intersect.y;
        }
    } catch (error) {}

    if (at == null) {
        return;
    }

    NpcbEditor.browser.call(
        "bteScenePlace",
        what.tostring(),
        format("%.1f,%.1f,%.1f", at.x, at.y + 100.0, at.z)
    );
}

function npcbCamLand(x, y, z) {
    if (!NpcbCam.on) {
        return;
    }

    NpcbCam.home = { x = npcbCamNum(x) + 150.0, y = npcbCamNum(y) + 50.0, z = npcbCamNum(z) };
    npcbEditorShow(false);
}
