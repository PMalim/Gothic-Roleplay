// The overlays of a rider. The game takes an animation from the overlay put on first, so the ones a trained fighter
// wears have to come after the sitting ones; otherwise the rider would stand up with a weapon in hand.
RideOverlay <- "HUMANS_RIDE_V3.MDS";
RideWeaponOverlay <- "HUMANS_RIDE_BOW.MDS";
RideSideOverlays <- ["HUMANS_RIDE_RIGHT.MDS", "HUMANS_RIDE_LEFT.MDS"];
RideStrikeTime <- 1300;

function rideHasOverlay(id, overlay = RideOverlay) {
    local list = getPlayerOverlays(id);
    if (list != null) {
        foreach (entry in list) {
            if (entry.toupper() == overlay) return true;
        }
    }
    return false;
}

function rideDropOverlay(id, overlay) {
    if (rideHasOverlay(id, overlay)) {
        removePlayerOverlay(id, overlay);
    }
}

// What the game itself puts on people who have learnt to fight.
function rideTraining(id) {
    local result = [];
    foreach (entry in [[WEAPON_1H, "HUMANS_1HST"], [WEAPON_2H, "HUMANS_2HST"], [WEAPON_BOW, "HUMANS_BOWT"]]) {
        local skill = getPlayerSkillWeapon(id, entry[0]);
        if (skill != null && skill >= 30) {
            result.append(entry[1] + (skill >= 60 ? "2" : "1") + ".MDS");
        }
    }
    return result;
}

function rideTakeOff(id) {
    rideDropOverlay(id, RideWeaponOverlay);
    foreach (overlay in RideSideOverlays) {
        rideDropOverlay(id, overlay);
    }
}

function rideSitting(id, pair) {
    if (!rideSits(pair.motion)) {
        rideTakeOff(id);
        pair.seated = false;
        return;
    }

    if (pair.seated && rideHasOverlay(id, RideWeaponOverlay)) {
        return;
    }

    pair.seated = true;
    local training = rideTraining(id);
    rideDropOverlay(id, RideWeaponOverlay);
    foreach (overlay in training) {
        removePlayerOverlay(id, overlay);
    }
    applyPlayerOverlay(id, RideWeaponOverlay);
    foreach (overlay in training) {
        applyPlayerOverlay(id, overlay);
    }
}

// The blow in passing has one name in the game, so its side is a matter of the overlay. It never changes during a blow.
function ridePassingSide(id, pair, now) {
    local animation = getPlayerAni(id);
    if (animation != null && animation.toupper().find("ATTACK") != null) {
        pair.strike = now + RideStrikeTime;
    }

    local wanted = RideSideOverlays[pair.side];
    if (now < pair.strike || rideHasOverlay(id, wanted)) {
        return;
    }

    rideDropOverlay(id, RideSideOverlays[1 - pair.side]);
    applyPlayerOverlay(id, wanted);
}

function rideStrikes() {
    if (rideLocal() && rideArmed(heroId)) {
        RidePairs[heroId].strike = getTickCount() + RideStrikeTime;
    }
}

addEventHandler("onKeyDown", function(key) {
    if (key == KEY_LCONTROL) {
        rideStrikes();
    }
});

addEventHandler("onMouseDown", function(button) {
    if (button == MOUSE_BUTTONLEFT) {
        rideStrikes();
    }
});
