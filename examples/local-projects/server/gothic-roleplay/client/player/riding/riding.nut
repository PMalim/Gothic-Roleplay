// The rider's M. root track moves the player. The horse mirrors that position
// with an in-place animation, including on observing clients.
RidePairs <- {};
RideClips <- ["", "IDLE", "WALK", "RUN", "FAST", "DODGEL", "DODGER", "BACKSTEP", "IDLE", "IDLE", "JUMP"];
RideJump <- 10;

function rideHumanClip(motion) {
    return motion == RideJump ? "T_PLUNDER" : "T_DANCE_0" + motion;
}

// The rider gets on and off standing up, so the sitting versions of the everyday animations wait.
function rideSits(motion) {
    return motion != 8 && motion != 9;
}

function rideLocal() {
    return heroId in RidePairs;
}

function rideVisible(id) {
    return isPlayerCreated(id) && (id == heroId || isPlayerStreamed(id)) && isPlayerDead(id) == false;
}

function rideLeave(id) {
    if (!(id in RidePairs)) return;
    local horse = RidePairs[id].horse;
    delete RidePairs[id];
    if (id == heroId) rideWeaponLeave();
    if (id == heroId) disableControls(Ui.isOpen() || chatInputIsOpen() || isConsoleOpen() || NpcbCam.on || NpcbEditor.visible);
    if (rideVisible(id)) {
        if (rideHasOverlay(id)) removePlayerOverlay(id, RideOverlay);
        rideTakeOff(id);
        playAni(id, "S_RUN");
    }
    if (rideVisible(horse)) playAni(horse, "S_RUN");
}

CSharpProtocol.on(RideStateMessage, function(message) {
    local id = message.rider;
    local now = getTickCount();
    if (id in RidePairs) {
        local old = RidePairs[id];
        if (message.serial == old.serial) {
            old.seen = now;
            old.side = message.side;
            return;
        }
        if (message.serial < old.serial) return;
        if (message.horse != old.horse) rideLeave(id);
    }
    if (message.motion == 0) {
        rideLeave(id);
        return;
    }
    local seated = id in RidePairs && RidePairs[id].seated;
    RidePairs[id] <- {
        horse = message.horse, motion = message.motion, serial = message.serial,
        seen = now, updated = now, retry = now, sent = now, started = false,
        side = message.side, seated = seated, strike = 0
    };
});

function rideSend(pair, wanted, now) {
    if (pair.motion == wanted || now < pair.sent) return;
    CSharpProtocol.send(RideInputMessage(wanted));
    pair.sent = now + 180;
}

addEventHandler("onKeyDown", function(key) {
    if (!rideLocal() || playerFocusBlocked()) return;
    local pair = RidePairs[heroId];
    if (pair.motion > 4 || rideArmed(heroId)) return;
    local dodge = key == KEY_Q ? 5 : key == KEY_E ? 6 : key == KEY_S ? 7 : key == KEY_SPACE ? RideJump : 0;
    if (dodge != 0) {
        CSharpProtocol.send(RideInputMessage(dodge));
        pair.sent = getTickCount() + 300;
    }
});

function rideControls(pair, now) {
    if (rideWeaponControls(pair, now)) {
        pair.updated = now;
        return;
    }
    if (!isControlsDisabled()) disableControls(true);
    local elapsed = now - pair.updated;
    pair.updated = now;
    if (pair.motion > 4) return;
    if (playerFocusBlocked() || RideWeapon.asked != 0) {
        rideSend(pair, 1, now);
        return;
    }
    local turn = (isKeyPressed(KEY_D) ? 1 : 0) - (isKeyPressed(KEY_A) ? 1 : 0);
    if (turn != 0 && elapsed > 0) {
        local speed = pair.motion == 4 ? 0.072 : pair.motion == 3 ? 0.094 : 0.126;
        local angle = getPlayerAngle(heroId) + turn * speed * (elapsed > 75 ? 75 : elapsed);
        if (angle >= 360.0) angle -= 360.0;
        if (angle < 0.0) angle += 360.0;
        setPlayerAngle(heroId, angle, false);
    }
    local gait = !isKeyPressed(KEY_W) ? 1 : isKeyPressed(KEY_LMENU) ? 4 : isKeyPressed(KEY_LSHIFT) ? 3 : 2;
    rideSend(pair, gait, now);
}

function rideRender(id, pair, now) {
    local horse = pair.horse;
    if (!rideVisible(id) || !rideVisible(horse)) {
        pair.started = false;
        pair.seated = false;
        return;
    }
    if (id == heroId) rideControls(pair, now);
    local p = getPlayerPosition(id);
    if (p == null) return;
    setPlayerAngle(horse, getPlayerAngle(id), false);
    setPlayerPosition(horse, p.x, p.y + 35.37, p.z);
    if (rideArmed(id) || (id == heroId && now < RideWeapon.drawn)) {
        // The saddle animation starts anew once the bow is put away.
        pair.started = false;
        rideWeaponHorse(id, horse);
        ridePassingSide(id, pair, now);
        return;
    }
    if (now < pair.retry || (pair.started && pair.motion > 4)) return;
    pair.retry = now + 180;
    if (!rideHasOverlay(id)) {
        applyPlayerOverlay(id, RideOverlay);
        if (!rideHasOverlay(id)) {
            if (id == heroId && pair.motion <= 4) rideSend(pair, 0, now);
            return;
        }
    }
    rideSitting(id, pair);
    local humanClip = rideHumanClip(pair.motion);
    local horseClip = "S_MOUNT_" + RideClips[pair.motion];
    local humanAni = getPlayerAni(id);
    local horseAni = getPlayerAni(horse);
    if (!pair.started || humanAni == null || humanAni.toupper() != humanClip)
        playAni(id, humanClip);
    if (!pair.started || horseAni == null || horseAni.toupper() != horseClip)
        playAni(horse, horseClip);
    pair.started = true;
}

addEventHandler("onRender", function() {
    if (!RidePairs.len()) return;
    local now = getTickCount();
    local expired = [];
    foreach (id, pair in RidePairs) {
        if (now - pair.seen > 4200 || (id == heroId && !rideVisible(id))) expired.append(id);
        else rideRender(id, pair, now);
    }
    foreach (id in expired) rideLeave(id);
});
