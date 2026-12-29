// Shooting and striking from the saddle belong to the game. The overlay has its animations in a sitting version,
// so here the rider only gets the game's controls for as long as the weapon is out.
RideWeaponDrawing <- 1500;
// Leaping, stepping aside and sneaking have no version for the saddle.
RideWeaponBlocked <- [GAME_SMOVE, GAME_STRAFELEFT, GAME_STRAFERIGHT, GAME_SNEAK];

RideTwoHanded <- (1 << 16) | (1 << 17);

RideWeapon <- { mode = WEAPONMODE_NONE, asked = 0, drawn = 0, stowed = 0, blocked = false };

function rideWeaponClip(animation) {
    if (animation == null) {
        return false;
    }

    local name = animation.toupper();
    return name.find("CBOW") == null && (name.find("BOW") != null || name.find("1H") != null || name.find("2H") != null);
}

function rideWeaponFits(mode) {
    return mode == WEAPONMODE_BOW || mode == WEAPONMODE_1HS || mode == WEAPONMODE_2HS || mode == WEAPONMODE_DAG;
}

function rideArmed(id) {
    return rideWeaponFits(getPlayerWeaponMode(id)) || rideWeaponClip(getPlayerAni(id));
}

function rideMeleeMode() {
    local weapon = getPlayerMeleeWeapon(heroId);
    if (weapon == null) {
        return WEAPONMODE_NONE;
    }

    return (weapon.flags & RideTwoHanded) != 0 ? WEAPONMODE_2HS : WEAPONMODE_1HS;
}

function rideWearsBow() {
    local weapon = getPlayerRangedWeapon(heroId);
    if (weapon == null) {
        return false;
    }

    local name = weapon.instance.toupper();
    return name.find("CROSSBOW") == null && name.find("ARMBRUST") == null;
}

function rideWeaponKeys(isBlocked) {
    if (RideWeapon.blocked == isBlocked) {
        return;
    }

    RideWeapon.blocked = isBlocked;
    foreach (key in RideWeaponBlocked) {
        disableLogicalKey(key, isBlocked);
    }
}

function rideWeaponLeave() {
    RideWeapon.asked = 0;
    RideWeapon.drawn = 0;
    rideWeaponKeys(false);
}

// The step of the horse that fits what the rider's body does; null keeps the step it has.
function rideWeaponGait(animation) {
    local name = animation == null ? "" : animation.toupper();
    if (name.find("RUNL") != null) {
        return "RUN";
    }
    if (name.find("WALKL") != null || name.find("SNEAKL") != null) {
        return "WALK";
    }
    if (name.find("JUMPB") != null) {
        return "BACKSTEP";
    }
    // Drawing and striking on the move happen above the hips only.
    return name.find("MOVE") != null ? null : "IDLE";
}

function rideWeaponHorse(id, horse) {
    local gait = rideWeaponGait(getPlayerAni(id));
    local current = getPlayerAni(horse);
    if (gait == null) {
        return;
    }

    local clip = "S_MOUNT_" + gait;
    if (current == null || current.toupper() != clip) {
        playAni(horse, clip);
    }
}

// The horse has to stand before the game takes over.
function rideWeaponDraw(pair, now) {
    if (now > RideWeapon.asked) {
        RideWeapon.asked = 0;
        return;
    }

    if (pair.motion != 1) {
        rideSend(pair, 1, now);
        return;
    }

    RideWeapon.asked = 0;
    RideWeapon.drawn = now + RideWeaponDrawing;
    playAni(heroId, "S_RUN");
    drawWeaponQueued(heroId, RideWeapon.mode);
}

// Returns true while the game steers the rider.
function rideWeaponControls(pair, now) {
    if (RideWeapon.asked != 0 && !playerFocusBlocked()) {
        rideWeaponDraw(pair, now);
    }

    local mode = getPlayerWeaponMode(heroId);
    if (mode != WEAPONMODE_NONE && !rideWeaponFits(mode) && now >= RideWeapon.stowed) {
        RideWeapon.stowed = now + RideWeaponDrawing;
        removeWeaponQueued(heroId);
    }

    local isGame = rideArmed(heroId) || now < RideWeapon.drawn;
    rideWeaponKeys(isGame);
    if (!isGame) {
        return false;
    }

    if (rideWeaponFits(mode)) {
        RideWeapon.drawn = 0;
        // Drawn over the riding animation, a weapon does not bring its own one for the legs.
        if (!rideWeaponClip(getPlayerAni(heroId))) {
            playAni(heroId, mode == WEAPONMODE_BOW ? "S_BOWRUN" : mode == WEAPONMODE_2HS ? "S_2HRUN" : "S_1HRUN");
        }
    }

    local isBlocked = playerFocusBlocked();
    if (isControlsDisabled() != isBlocked) {
        disableControls(isBlocked);
    }
    return true;
}

addEventHandler("onKeyDown", function(key) {
    if ((key != KEY_1 && key != KEY_2) || !rideLocal() || playerFocusBlocked() || RidePairs[heroId].motion > 4) {
        return;
    }

    local mode = key == KEY_1 ? rideMeleeMode() : rideWearsBow() ? WEAPONMODE_BOW : WEAPONMODE_NONE;
    if (mode != WEAPONMODE_NONE && getPlayerWeaponMode(heroId) == WEAPONMODE_NONE && !rideArmed(heroId)) {
        RideWeapon.mode = mode;
        RideWeapon.asked = getTickCount() + RideWeaponDrawing;
    }
});

// Nobody aims at their own horse.
addEventHandler("onFocusCollect", function(list) {
    if (!rideLocal()) {
        return;
    }

    local horse = getPlayerPtr(RidePairs[heroId].horse);
    for (local i = list.len() - 1; i >= 0; i--) {
        local entry = list[i];
        local pointer = typeof entry == "userpointer" ? entry : entry.ptr;
        if (pointer == horse) {
            list.remove(i);
        }
    }
});
