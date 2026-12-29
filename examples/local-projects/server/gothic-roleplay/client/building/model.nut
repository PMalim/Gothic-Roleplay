// Turns a description from the server into an object of the game. Also used for the preview in the editor.
BUILT_THING <- 0;
BUILT_MOB <- 1;
BUILT_EFFECT <- 2;

// The kind of a mob decides how the hero uses it.
function builtMobOf(model) {
    if (model.find("BEDHIGH") == 0) {
        return MobBed(model);
    }

    if (model.find("DOOR") == 0) {
        return MobDoor(model);
    }

    if (model.find("LADDER") == 0) {
        return MobLadder(model);
    }

    if (model.find("VWHEEL") == 0) {
        return MobWheel(model);
    }

    if (model.find("LEVER") == 0 || model.find("TOUCHPLATE") == 0 || model.find("TURNSWITCH") == 0) {
        return MobSwitch(model);
    }

    if (model.find("FIREPLACE") == 0) {
        return builtFireOf(model);
    }

    return MobInter(model);
}

// The flames the game itself gives to these models.
function builtFireOf(model) {
    local fire = MobFire(model);
    local size = "FIRETREE_LARGE.ZEN";

    if (model.find("LAMP") != null) {
        size = "FIRETREE_LAMP.ZEN";
    } else if (model.find("HIGH") != null) {
        size = "FIRETREE_MEDIUM.ZEN";
    }

    fire.fireSlot = "BIP01 FIRE";
    fire.fireVobtreeName = size;
    return fire;
}

function builtCreate(thing) {
    local vob = thing.kind == BUILT_MOB ? builtMobOf(thing.model) : Vob(thing.model);

    if (thing.kind == BUILT_MOB && thing.name != "") {
        vob.name = thing.name;
    }

    vob.addToWorld();
    builtPlace(vob, thing);

    if (thing.kind == BUILT_EFFECT) {
        builtKeepEffect(vob);
    } else {
        vob.cdStatic = thing.solid;
        vob.cdDynamic = thing.solid;
    }

    return vob;
}

function builtPlace(vob, thing) {
    vob.setPosition(thing.x, thing.y, thing.z);
    vob.setRotation(thing.pitch, thing.yaw, thing.roll);
    vob.setScale(thing.scale, thing.scale, thing.scale);
}

// Otherwise the game removes the object together with the last particle.
function builtKeepEffect(vob) {
    try {
        vob.visual.neverDies = true;
        vob.visual.dontKillWhenDone = true;
    } catch (error) {}
}

function builtRemove(vob) {
    try {
        vob.removeFromWorld();
    } catch (error) {}
}
