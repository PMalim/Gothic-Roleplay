// Every frame of the editor camera.
function npcbCamRender() {
    local camera = NpcbCam;
    local delta = WorldTimer.frameTimeSecs;

    if (delta > 0.1) {
        delta = 0.1;
    }

    // Before the camera moves: the game still projects the screen from the place of the last frame.
    npcbPlaceUnderCursor();

    local keys = npcbCamKeys();
    if (keys & NPCB_CAM_TURN_LEFT) {
        camera.yaw -= camera.turnRate * delta;
    }

    if (keys & NPCB_CAM_TURN_RIGHT) {
        camera.yaw += camera.turnRate * delta;
    }

    local moveKeys =
        NPCB_CAM_FORWARD
        | NPCB_CAM_BACK
        | NPCB_CAM_LEFT
        | NPCB_CAM_RIGHT
        | NPCB_CAM_UP
        | NPCB_CAM_DOWN;

    if (keys & moveKeys) {
        npcbCamDetach();
        local move = camera.speed * delta * ((keys & NPCB_CAM_FAST) ? 4.0 : 1.0);
        // While placing, W and S glide over the ground instead of flying into it.
        local isPlacing = NpcbPlace.mode != 0;
        local forward = npcbCamDirection(camera.yaw, isPlacing ? 0.0 : camera.pitch);
        local right = npcbCamDirection(camera.yaw + 90.0, 0.0);

        local along =
            ((keys & NPCB_CAM_FORWARD) ? 1.0 : 0.0)
            - ((keys & NPCB_CAM_BACK) ? 1.0 : 0.0);

        local side = ((keys & NPCB_CAM_RIGHT) ? 1.0 : 0.0) - ((keys & NPCB_CAM_LEFT) ? 1.0 : 0.0);
        local lift = ((keys & NPCB_CAM_UP) ? 1.0 : 0.0) - ((keys & NPCB_CAM_DOWN) ? 1.0 : 0.0);
        camera.x += (forward.x * along + right.x * side) * move;
        camera.y += (forward.y * along + lift) * move;
        camera.z += (forward.z * along + right.z * side) * move;
    }

    local target = npcbCamTarget();
    local viewYaw = camera.yaw;
    local viewPitch = camera.pitch;

    if (target != null) {
        local ease = 1.0 - exp(-9.0 * delta);
        camera.tx += (target.x - camera.tx) * ease;
        camera.ty += (target.y + 30.0 - camera.ty) * ease;
        camera.tz += (target.z - camera.tz) * ease;
        camera.blend += (1.0 - camera.blend) * ease;

        if (camera.goalPitch != null) {
            camera.pitch += (camera.goalPitch - camera.pitch) * ease;
            if (fabs(camera.goalPitch - camera.pitch) < 0.5) {
                camera.goalPitch = null;
            }
        }

        npcbCamClamp();
        local direction = npcbCamDirection(camera.yaw, camera.pitch);
        local reach = camera.dist;

        try {
            local hit = GameWorld.traceRayFirstHit(
                Vec3(camera.tx, camera.ty, camera.tz),
                Vec3(
                    -direction.x * camera.dist,
                    -direction.y * camera.dist,
                    -direction.z * camera.dist
                ),
                camera.rayFlags
            );

            if (hit != null) {
                local point = hit.intersect;

                reach =
                    getDistance3d(camera.tx, camera.ty, camera.tz, point.x, point.y, point.z)
                    * 0.9;

                if (reach < 80.0) {
                    reach = 80.0;
                }
            }
        } catch (error) {}

        camera.x = camera.tx - direction.x * reach;
        camera.y = camera.ty - direction.y * reach;
        camera.z = camera.tz - direction.z * reach;
        local offset = npcbCamOffset();
        viewYaw = camera.yaw + offset.yaw * camera.blend;
        viewPitch = camera.pitch + offset.pitch * camera.blend;

        if (viewPitch > 88.0) {
            viewPitch = 88.0;
        }

        if (viewPitch < -88.0) {
            viewPitch = -88.0;
        }
    } else {
        npcbCamClamp();
    }

    Camera.setPosition(camera.x, camera.y, camera.z);
    Camera.setRotation(viewPitch, viewYaw, 0.0);
    setPlayerPosition(heroId, camera.x, camera.y - 170.0, camera.z);
    npcbHeroCalm(true);

    npcbPlaceRender();
    npcbCamRing(camera.selected, 255, 200, 60);

    if (camera.hover != camera.selected) {
        npcbCamRing(camera.hover, 235, 235, 235);
    }
}

function npcbCamRing(id, r, g, b) {
    local center = npcbCamSpot(id);
    if (center == null) {
        return;
    }

    local y = center.y - 85.0;
    local px = center.x + 60.0;
    local pz = center.z;

    for (local i = 1; i <= 16; i++) {
        local angle = i * PI / 8.0;
        local nx = center.x + cos(angle) * 60.0;
        local nz = center.z + sin(angle) * 60.0;
        drawLine3d(px, y, pz, nx, y, nz, r, g, b, false);
        px = nx;
        pz = nz;
    }
}
