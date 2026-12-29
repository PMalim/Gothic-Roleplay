// The placed objects: all are known, only those near the hero (or the editor camera) stand in the world.
BUILT_NEAR <- 10000.0;
BUILT_FAR <- 12000.0;
BUILT_PERIOD <- 400;
// Creating many at once would stop the picture for a moment.
BUILT_AT_ONCE <- 15;

// hidden: the one held in the editor, whose preview stands there instead.
Built <- { things = {}, vobs = {}, stale = {}, hidden = null, updatesAt = 0 };

function builtRead(message) {
    if (message.isWhole) {
        builtForgetAll();
    }

    foreach (id in message.gone) {
        if (id in Built.things) {
            delete Built.things[id];
        }

        Built.stale[id] <- true;
    }

    foreach (i, id in message.ids) {
        Built.things[id] <- {
            kind = message.kinds[i],
            model = message.models[i],
            name = message.names[i],
            x = message.places[i * 3],
            y = message.places[i * 3 + 1],
            z = message.places[i * 3 + 2],
            yaw = message.angles[i * 3],
            pitch = message.angles[i * 3 + 1],
            roll = message.angles[i * 3 + 2],
            scale = message.scales[i],
            solid = message.solid[i],
        };
        Built.stale[id] <- true;
    }

    Built.updatesAt = 0;
}

function builtForgetAll() {
    foreach (id, vob in Built.vobs) {
        Built.stale[id] <- true;
    }

    Built.things = {};
}

function builtHide(id) {
    Built.hidden = id;
    Built.updatesAt = 0;
}

// Taking a mob away from under somebody who uses it can end the game.
function builtIsUsed(id) {
    try {
        return Built.vobs[id].npcsCurrent > 0;
    } catch (error) {
        // Not a mob.
        return false;
    }
}

function builtEye() {
    if (NpcbCam.on) {
        return { x = NpcbCam.x, y = NpcbCam.y, z = NpcbCam.z };
    }

    return isPlayerCreated(heroId) ? getPlayerPosition(heroId) : null;
}

function builtDistance(thing, eye) {
    return getDistance3d(thing.x, thing.y, thing.z, eye.x, eye.y, eye.z);
}

function builtUpdate() {
    local eye = builtEye();
    if (eye == null) {
        return;
    }

    builtClean(eye);
    builtFill(eye);
}

function builtClean(eye) {
    local gone = [];
    foreach (id, vob in Built.vobs) {
        local isWanted =
            id in Built.things
            && id != Built.hidden
            && !(id in Built.stale)
            && builtDistance(Built.things[id], eye) <= BUILT_FAR;

        if (!isWanted && !builtIsUsed(id)) {
            gone.append(id);
        }
    }

    foreach (id in gone) {
        builtRemove(Built.vobs[id]);
        delete Built.vobs[id];
    }
}

function builtFill(eye) {
    local left = BUILT_AT_ONCE;
    foreach (id, thing in Built.things) {
        if (id in Built.vobs || id == Built.hidden || builtDistance(thing, eye) > BUILT_NEAR) {
            continue;
        }

        if (left-- <= 0) {
            Built.updatesAt = 0;
            return;
        }

        if (id in Built.stale) {
            delete Built.stale[id];
        }

        try {
            Built.vobs[id] <- builtCreate(thing);
        } catch (error) {
            print("[building] " + thing.model + ": " + error);
            // A model this game does not have would be tried again and again.
            delete Built.things[id];
            return;
        }
    }
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (now >= Built.updatesAt) {
        Built.updatesAt = now + BUILT_PERIOD;
        builtUpdate();
    }
});

CSharpProtocol.on(BuiltMessage, builtRead);
