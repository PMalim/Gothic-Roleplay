// The point the editor camera looks at.
function npcbCamOffset() {
    local fovX = 90.0;
    local fovY = 60.0;

    try {
        local fov = Camera.getFOV();
        if (fov.x > 10.0 && fov.y > 10.0) {
            fovX = fov.x;
            fovY = fov.y;
        }
    } catch (error) {}

    local cx = (NpcbCam.left + NpcbCam.right) / 2.0;
    local cy = (NpcbCam.top + NpcbCam.bottom) / 2.0;

    return {
        yaw = -atan((cx - 0.5) * 2.0 * tan(fovX * PI / 360.0)) * 180.0 / PI,
        pitch = atan((0.5 - cy) * 2.0 * tan(fovY * PI / 360.0)) * 180.0 / PI,
    };
}

function npcbCamReport() {
    if (NpcbEditor.browser == null) {
        return;
    }

    try {
        NpcbEditor.browser.call("bteCamera", NpcbCam.known != null);
    } catch (error) {}
}

function npcbCamClamp() {
    local camera = NpcbCam;
    if (camera.pitch > 85.0) {
        camera.pitch = 85.0;
    }

    if (camera.pitch < -85.0) {
        camera.pitch = -85.0;
    }

    while (camera.yaw >= 360.0) {
        camera.yaw -= 360.0;
    }

    while (camera.yaw < 0.0) {
        camera.yaw += 360.0;
    }
}

// A character that is not streamed exists here at 0,0,0, so only the server knows where it is.
function npcbCamSpot(id) {
    if (id < 0 || !isPlayerCreated(id) || isPlayerStreamed(id) != true) {
        return null;
    }

    return getPlayerPosition(id);
}

function npcbCamTarget() {
    local position = npcbCamSpot(NpcbCam.follow);
    if (position != null) {
        NpcbCam.known = { x = position.x, y = position.y, z = position.z };
    }

    return NpcbCam.known;
}

// The place from the server while the camera follows; the game's own one is newer once the character is streamed.
function npcbCamKnown(x, y, z) {
    if (NpcbCam.known == null || npcbCamSpot(NpcbCam.follow) != null) {
        return;
    }

    NpcbCam.known = { x = npcbCamNum(x), y = npcbCamNum(y), z = npcbCamNum(z) };
}

function npcbCamDetach() {
    local camera = NpcbCam;
    if (camera.follow < 0 && camera.known == null) {
        return;
    }

    local offset = npcbCamOffset();
    camera.yaw += offset.yaw * camera.blend;
    camera.pitch += offset.pitch * camera.blend;
    camera.follow = -1;
    camera.known = null;
    camera.goalPitch = null;
    camera.blend = 0.0;
    npcbCamClamp();
    npcbCamReport();
}
