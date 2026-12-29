// The height is counted from the middle of the body.
LobbyShots <- {
    body = { distance = 330.0, height = 10.0, pitch = 3.0, side = 0.3 },
    face = { distance = 125.0, height = 78.0, pitch = 3.0, side = 0.3 },
};

// The shot "view" is not here: it is the flight over the island.
LobbyCamera <- {
    shot = "view",
    start = 0.0,
    turn = 0.0,
    zoom = 1.0,
    now = null,
    frameAt = 0,
};

LobbyCameraSpeed <- 6.0;

function lobbyCameraReset() {
    LobbyCamera.shot = "view";
    LobbyCamera.start = LobbyPlace.angle;
    LobbyCamera.zoom = 1.0;
    LobbyCamera.now = null;
    lobbyCameraTurn(-LobbyCamera.turn);
}

function lobbyCameraShoot(name) {
    if (LobbyCamera.shot == name) {
        return;
    }

    if (LobbyCamera.shot == "view" || name == "view") {
        LobbyCamera.now = null;
    }

    LobbyCamera.shot = name;
    LobbyCamera.zoom = 1.0;
    lobbyCameraTurn(-LobbyCamera.turn);
}

function lobbyCameraTurn(by) {
    LobbyCamera.turn += by;
    setPlayerAngle(heroId, LobbyCamera.start + LobbyCamera.turn);
}

function lobbyCameraZoom(direction) {
    LobbyCamera.zoom = uiClamp(LobbyCamera.zoom - direction * 0.1, 0.6, 1.3);
}

function lobbyCameraGoal(height) {
    local shot = LobbyShots[LobbyCamera.shot];
    return {
        distance = shot.distance * LobbyCamera.zoom,
        height = (LobbyPlace.middle + shot.height) * height,
        pitch = shot.pitch,
        side = shot.side,
    };
}

function lobbyCameraBlend(goal, seconds) {
    if (LobbyCamera.now == null) {
        LobbyCamera.now = clone goal;
        return;
    }

    local part = uiMin(1.0, seconds * LobbyCameraSpeed);
    foreach (name, value in goal) {
        LobbyCamera.now[name] += (value - LobbyCamera.now[name]) * part;
    }
}

// Looks at the place and not at the character, so the picture is still whatever the body does.
function lobbyCameraFrame(height) {
    if (LobbyCamera.shot == "view") {
        lobbyFlightFrame();
        return;
    }

    local tick = getTickCount();
    lobbyCameraBlend(lobbyCameraGoal(height), uiMin(200, tick - LobbyCamera.frameAt) / 1000.0);
    LobbyCamera.frameAt = tick;

    local at = LobbyCamera.now;
    local yaw = LobbyCamera.start + 180.0;
    while (yaw >= 360.0) {
        yaw -= 360.0;
    }

    local radians = yaw * PI / 180.0;
    local aside = at.distance * at.side;

    Camera.setPosition(
        LobbyPlace.x - sin(radians) * at.distance - cos(radians) * aside,
        LobbyPlace.floor + at.height,
        LobbyPlace.z - cos(radians) * at.distance + sin(radians) * aside
    );
    Camera.setRotation(at.pitch, yaw, 0.0);
}
