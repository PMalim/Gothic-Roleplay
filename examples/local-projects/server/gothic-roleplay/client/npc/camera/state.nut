// State and keys of the editor camera.
NPCB_CAM_FORWARD <- 1;
NPCB_CAM_BACK <- 2;
NPCB_CAM_LEFT <- 4;
NPCB_CAM_RIGHT <- 8;
NPCB_CAM_UP <- 16;
NPCB_CAM_DOWN <- 32;
NPCB_CAM_FAST <- 64;
NPCB_CAM_TURN_LEFT <- 128;
NPCB_CAM_TURN_RIGHT <- 256;

NpcbCam <- {
    on = false,
    x = 0.0,
    y = 0.0,
    z = 0.0,
    yaw = 0.0,
    pitch = 0.0,
    follow = -1,
    known = null,
    tx = 0.0,
    ty = 0.0,
    tz = 0.0,
    dist = 450.0,
    blend = 0.0,
    goalPitch = null,
    keys = 0,
    typing = false,
    npcs = [],
    selected = -1,
    hover = -1,
    left = 0.0,
    top = 0.0,
    right = 1.0,
    bottom = 1.0,
    home = null,
    speed = 900.0,
    look = 0.2,
    turnRate = 90.0,
    rayFlags = TRACERAY_STAT_POLY | TRACERAY_POLY_IGNORE_TRANSP,
};

function npcbCamNum(value) {
    try {
        return value.tofloat();
    } catch (error) {
        return 0.0;
    }
}

function npcbCamDirection(yaw, pitch) {
    local yawRadians = yaw * PI / 180.0;
    local pitchRadians = pitch * PI / 180.0;

    return {
        x = sin(yawRadians) * cos(pitchRadians),
        y = -sin(pitchRadians),
        z = cos(yawRadians) * cos(pitchRadians),
    };
}
