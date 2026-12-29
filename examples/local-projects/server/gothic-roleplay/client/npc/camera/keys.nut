// Keys that move the editor camera.
function npcbCamKeys() {
    local camera = NpcbCam;
    if (camera.typing || isConsoleOpen()) {
        return 0;
    }

    if (isKeyPressed(KEY_LCONTROL) || isKeyPressed(KEY_RCONTROL)) {
        return 0;
    }

    local keys = camera.keys;
    if (isKeyPressed(KEY_W)) {
        keys = keys | NPCB_CAM_FORWARD;
    }

    if (isKeyPressed(KEY_S)) {
        keys = keys | NPCB_CAM_BACK;
    }

    if (isKeyPressed(KEY_A)) {
        keys = keys | NPCB_CAM_LEFT;
    }

    if (isKeyPressed(KEY_D)) {
        keys = keys | NPCB_CAM_RIGHT;
    }

    if (isKeyPressed(KEY_E)) {
        keys = keys | NPCB_CAM_UP;
    }

    if (isKeyPressed(KEY_Q)) {
        keys = keys | NPCB_CAM_DOWN;
    }

    if (isKeyPressed(KEY_LSHIFT) || isKeyPressed(KEY_RSHIFT)) {
        keys = keys | NPCB_CAM_FAST;
    }

    if (isKeyPressed(KEY_LEFT)) {
        keys = keys | NPCB_CAM_TURN_LEFT;
    }

    if (isKeyPressed(KEY_RIGHT)) {
        keys = keys | NPCB_CAM_TURN_RIGHT;
    }

    return keys;
}
