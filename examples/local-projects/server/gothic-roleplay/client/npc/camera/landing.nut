// The hero travels with the editor camera, so for the game he falls all the time. Here he is put back on the ground gently:
// without the speed of that fall, without its damage and without lying on the ground.
NPCB_LANDING_FRAMES <- 8;
NPCB_LANDING_SAFE <- 3000;
NPCB_LANDING_SEARCH <- 1500.0;

NpcbLanding <- { place = null, frames = 0, safeUntil = 0 };

function npcbHeroCalm(isFlying) {
    try {
        local hero = Npc(getPlayerPtr(heroId));
        hero.overrideFallDownHeight = isFlying;
        hero.fallDownHeight = 0.0;
        hero.fallDownDamage = 0;
        hero.rigidBody.velocity = Vec3(0.0, 0.0, 0.0);
        hero.rigidBody.gravityOn = !isFlying;
    } catch (error) {}
}

// He could have opened the editor in the middle of a jump.
function npcbLandingPlace(home) {
    local ground = npcbGroundY(home.x, home.y + 50.0, home.z, NPCB_LANDING_SEARCH);
    return { x = home.x, y = ground == null ? home.y : ground + 100.0, z = home.z };
}

function npcbLandingStart(home) {
    NpcbLanding.place = npcbLandingPlace(home);
    NpcbLanding.frames = NPCB_LANDING_FRAMES;
    NpcbLanding.safeUntil = getTickCount() + NPCB_LANDING_SAFE;
    npcbLandingHold();
    addEventHandler("onRender", npcbLandingRender);
}

function npcbLandingHold() {
    local place = NpcbLanding.place;
    setPlayerPosition(heroId, place.x, place.y, place.z);
    npcbHeroCalm(true);
}

function npcbLandingRender() {
    if (--NpcbLanding.frames > 0) {
        npcbLandingHold();
        return;
    }

    npcbLandingEnd();
}

function npcbLandingEnd() {
    if (NpcbLanding.place == null) {
        return;
    }

    NpcbLanding.place = null;
    removeEventHandler("onRender", npcbLandingRender);

    if (isPlayerCreated(heroId)) {
        npcbHeroCalm(false);
        setPlayerOnFloor(heroId);
        setPlayerVisualAlpha(heroId, 1.0);
    }

    setFreeze(false);
}

function npcbLandingIsSafe() {
    return NpcbCam.on || NpcbLanding.place != null || getTickCount() < NpcbLanding.safeUntil;
}

addEventHandler("onPlayerDamageClient", function(killer, player, description) {
    if (killer == null && player == heroId && npcbLandingIsSafe()) {
        cancelEvent();
    }
});
