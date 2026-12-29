// Turns the editor camera on and off.
function npcbCamStart() {
    local camera = NpcbCam;
    if (camera.on || !isPlayerCreated(heroId)) {
        return;
    }

    // Opened again before he touched the ground.
    npcbLandingEnd();
    local hero = getPlayerPosition(heroId);
    if (hero == null) {
        return;
    }

    camera.home = { x = hero.x, y = hero.y, z = hero.z };
    local position = Camera.getPosition();
    local rotation = Camera.getRotation();
    camera.x = position.x;
    camera.y = position.y;
    camera.z = position.z;
    camera.pitch = rotation.x > 180.0 ? rotation.x - 360.0 : rotation.x;
    camera.yaw = rotation.y;
    local open = false;

    try {
        local roof = GameWorld.traceRayFirstHit(
            Vec3(hero.x, hero.y + 100.0, hero.z),
            Vec3(0.0, 900.0, 0.0),
            camera.rayFlags
        );

        open = roof == null;
    } catch (error) {}

    if (open) {
        local back = npcbCamDirection(camera.yaw, 0.0);
        camera.x = hero.x - back.x * 400.0;
        camera.y = hero.y + 550.0;
        camera.z = hero.z - back.z * 400.0;
        camera.pitch = 35.0;
    }

    camera.follow = -1;
    camera.known = null;
    camera.goalPitch = null;
    camera.blend = 0.0;
    camera.keys = 0;
    camera.typing = false;
    camera.hover = -1;
    camera.on = true;
    Camera.modeChangeEnabled = false;
    Camera.movementEnabled = false;
    setFreeze(true);
    setPlayerVisualAlpha(heroId, 0.0);
    addEventHandler("onRender", npcbCamRender);
}

function npcbCamStop() {
    local camera = NpcbCam;
    if (!camera.on) {
        return;
    }

    camera.on = false;
    npcbPlaceStop();
    removeEventHandler("onRender", npcbCamRender);

    Camera.modeChangeEnabled = true;
    Camera.movementEnabled = true;

    if (camera.home != null && isPlayerCreated(heroId)) {
        npcbLandingStart(camera.home);
        return;
    }

    setFreeze(false);
    setPlayerVisualAlpha(heroId, 1.0);
}
