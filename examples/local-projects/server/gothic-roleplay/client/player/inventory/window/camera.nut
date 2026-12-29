// While the inventory is open the camera stands before the hero, so the hero is seen through the open frame.
PlayerWornCamera <- {
    figure = null,
    on = false,
    taken = false,
    angle = 0.0,
    turn = 0.0,
    health = 0,
};

// The body with some air above and below, in centimetres, and the part of the frame it may fill.
PlayerWornBody <- 190.0;
PlayerWornFill <- 0.86;
PlayerWornNearest <- 90.0;
// When a wall stands before the hero, the camera looks for a free side, the closest to the face first.
PlayerWornSides <- [0.0, 35.0, -35.0, 70.0, -70.0, 110.0, -110.0, 180.0];

// Nobody should be looking at their clothes in a fight or from a saddle.
function playerWornCameraAllowed() {
    return Ui.sizeClass != "small"
        && isPlayerCreated(heroId)
        && getPlayerWeaponMode(heroId) == WEAPONMODE_NONE
        && !rideLocal()
        && !NpcbCam.on;
}

function playerWornCameraStart(figure) {
    local camera = PlayerWornCamera;
    if (camera.on || !playerWornCameraAllowed()) {
        return;
    }

    camera.figure = figure.weakref();
    camera.on = true;
    camera.taken = false;
    camera.health = getPlayerHealth(heroId);
    addEventHandler("onRender", playerWornCameraFrame);
}

function playerWornCameraStop() {
    local camera = PlayerWornCamera;
    if (!camera.on) {
        return;
    }

    camera.on = false;
    camera.figure = null;
    removeEventHandler("onRender", playerWornCameraFrame);

    // The camera of the editor took over in the meantime and gives it back itself.
    if (camera.taken && !NpcbCam.on) {
        Camera.modeChangeEnabled = true;
        Camera.movementEnabled = true;
    }

    camera.taken = false;
}

function playerWornCameraTurn(degrees) {
    PlayerWornCamera.turn += degrees;
}

function playerWornCameraTake(hero, shot) {
    local camera = PlayerWornCamera;
    camera.angle = getPlayerAngle(heroId);
    camera.turn = playerWornFreeSide(hero, shot);
    camera.taken = true;
    Camera.modeChangeEnabled = false;
    Camera.movementEnabled = false;
}

function playerWornFreeSide(hero, shot) {
    local best = 0.0;
    local most = 0.0;

    foreach (side in PlayerWornSides) {
        local free = playerWornFreePart(hero, playerWornArm(shot, side));
        if (free >= 1.0) {
            return side;
        }

        if (free > most) {
            most = free;
            best = side;
        }
    }

    return best;
}

function playerWornFieldOfView() {
    local fov = Camera.getFOV();
    return fov != null && fov.x > 10.0 ? fov.x : 90.0;
}

// How far the camera stands and how much aside, so the body fills the frame wherever the frame is on the screen.
function playerWornShot(figure) {
    local perPixel = PlayerWornBody / (PlayerWornFill * figure.rh);
    return {
        distance = perPixel * Ui.width / (2.0 * tan(playerWornFieldOfView() * PI / 360.0)),
        aside = (figure.rx + figure.rw / 2.0 - Ui.width / 2.0) * perPixel,
        up = (figure.ry + figure.rh / 2.0 - Ui.height / 2.0) * perPixel,
    };
}

function playerWornYaw(side) {
    local yaw = (PlayerWornCamera.angle + side + 180.0) % 360.0;
    return yaw < 0.0 ? yaw + 360.0 : yaw;
}

// The way from the hero to the camera.
function playerWornArm(shot, side) {
    local yaw = playerWornYaw(side) * PI / 180.0;
    return {
        x = -sin(yaw) * shot.distance - cos(yaw) * shot.aside,
        y = shot.up,
        z = -cos(yaw) * shot.distance + sin(yaw) * shot.aside,
    };
}

// The part of the way without walls, 1.0 for all of it.
function playerWornFreePart(hero, arm) {
    local hit = GameWorld.traceRayFirstHit(
        Vec3(hero.x, hero.y, hero.z),
        Vec3(arm.x, arm.y, arm.z),
        NpcbCam.rayFlags
    );

    if (hit == null) {
        return 1.0;
    }

    local length = sqrt(arm.x * arm.x + arm.y * arm.y + arm.z * arm.z);
    local at = hit.intersect;
    local reach = getDistance3d(hero.x, hero.y, hero.z, at.x, at.y, at.z) * 0.9;
    return uiClamp(reach / length, uiMin(1.0, PlayerWornNearest / length), 0.99);
}

function playerWornCameraFrame() {
    local camera = PlayerWornCamera;
    local figure = camera.figure;
    local hero = getPlayerPosition(heroId);

    // Somebody strikes the hero: the player has to see it.
    if (figure == null || hero == null || getPlayerHealth(heroId) < camera.health || !playerWornCameraAllowed()) {
        playerWornCameraStop();
        return;
    }

    camera.health = getPlayerHealth(heroId);
    if (!figure.shown || figure.rh <= 0) {
        return;
    }

    local shot = playerWornShot(figure);
    if (!camera.taken) {
        playerWornCameraTake(hero, shot);
    }

    local arm = playerWornArm(shot, camera.turn);
    local free = playerWornFreePart(hero, arm);
    Camera.setPosition(hero.x + arm.x * free, hero.y + arm.y * free, hero.z + arm.z * free);
    Camera.setRotation(0.0, playerWornYaw(camera.turn), 0.0);
}
