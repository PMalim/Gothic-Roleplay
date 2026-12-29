// A small world for the prologue: remembers every actor and thing, so a test sees where they are and what is left.
FakeScene <- { actors = {}, things = [], sounds = [], next = -1, breaks = false, shots = [] };

class Vec3 {
    x = 0.0;
    y = 0.0;
    z = 0.0;

    constructor(vx, vy, vz) {
        x = vx;
        y = vy;
        z = vz;
    }
}

class FakeMatrix {
    right = null;
    up = null;
    at = null;

    function setRightVector(v) { right = v; }
    function setUpVector(v) { up = v; }
    function setAtVector(v) { at = v; }
}

class Vob {
    model = "";
    matrix = null;
    cdStatic = true;
    cdDynamic = true;
    physicsEnabled = true;
    position = null;

    constructor(name) {
        model = name;
        matrix = FakeMatrix();
    }

    function addToWorld() { FakeScene.things.append(this); }
    function setPosition(x, y, z) { position = Vec3(x, y, z); }
    function removeFromWorld() { FakeScene.things.remove(FakeScene.things.find(this)); }
}

class Sound {
    file = "";
    volume = 1.0;
    on = false;

    constructor(name) { file = name; }
    function play() { on = true; FakeScene.sounds.append(this); }
    function stop() { on = false; }
}

getroottable()["createNpc"] <- function(name) {
    if (FakeScene.breaks && FakeScene.next < -4) {
        throw "no more creatures";
    }

    local id = FakeScene.next--;
    FakeScene.actors[id] <- { instance = "", position = Vec3(0.0, 0.0, 0.0), angle = 0.0, ani = "", played = [], overlays = [], mode = 0 };
    return id;
};
getroottable()["spawnNpc"] <- function(id, instance = "PC_HERO") { FakeScene.actors[id].instance = instance; return true; };
getroottable()["destroyNpc"] <- function(id) { delete FakeScene.actors[id]; return true; };
getroottable()["setPlayerCollision"] <- function(id, on) {};
getroottable()["enablePlayerInterpolation"] <- function(id, on) {};
getroottable()["setPlayerOnFloor"] <- function(id) {};
getroottable()["giveItem"] <- function(id, item, amount) {};
FakeScene.actors[heroId] <- { instance = "PC_HERO", position = Vec3(0.0, 0.0, 0.0), angle = 0.0, ani = "", played = [], overlays = [], mode = 0 };

getPlayerPosition = @(id) id in FakeScene.actors ? FakeScene.actors[id].position : null;
getroottable()["setPlayerPosition"] <- function(id, x, y, z) { FakeScene.actors[id].position = Vec3(x, y, z); };
setPlayerAngle = function(id, angle, smooth = true) { FakeScene.actors[id].angle = angle; };
getPlayerAni = @(id) id in FakeScene.actors ? FakeScene.actors[id].ani : "";
playAni = function(id, name) { FakeScene.actors[id].ani = name; FakeScene.actors[id].played.append(name); };
applyPlayerOverlay = function(id, name) { FakeScene.actors[id].overlays.append(name); };
getroottable()["setPlayerWeaponMode"] <- function(id, mode) { FakeScene.actors[id].mode = mode; };
equipItem = function(id, item, slot = -1) {};
getPlayerName = @(id) id == heroId ? "Edgar" : null;
// The strength decides whether the sword can be worn; changing the mode never fills the hand, as it was seen in the game.
getroottable()["setPlayerStrength"] <- function(id, points) { FakeScene.actors[id].strength <- points; };
getroottable()["setPlayerDexterity"] <- function(id, points) {};
equipItem = function(id, item, slot = -1) {
    local actor = FakeScene.actors[id];
    if (item.instance.find("ITMW_") == 0 && "strength" in actor && actor.strength >= 60) {
        actor.belt <- item;
    }
    return true;
};
// A creature far away does not answer to the queue.
getroottable()["drawWeaponQueued"] <- function(id, mode) { FakeScene.actors[id].asked <- mode; };
getPlayerWeaponMode = @(id) id in FakeScene.actors ? FakeScene.actors[id].mode : 0;
unequipItem = function(id, item) { FakeScene.actors[id].belt = null; return true; };
getPlayerMeleeWeapon = @(id) "belt" in FakeScene.actors[id] ? FakeScene.actors[id].belt : null;
class Npc {
    actor = null;
    constructor(pointer) { actor = FakeScene.actors[pointer]; }
    function key(slot) { return slot == "ZS_RIGHTHAND" ? "hand" : "belt"; }
    function getSlotItem(slot) { return key(slot) in actor ? actor[key(slot)] : null; }
    function putInSlot(slot, item, inside) { actor[key(slot)] <- item; }
    function removeFromSlot(slot, drop, effect) { actor[key(slot)] <- null; }
}
