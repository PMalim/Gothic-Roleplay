// The animation of walking and running that fits the model and the weapon.
function NpcbMotion::variants() {
    local own = prefix();
    local list = [own];

    if (own != "") {
        list.append("");
    }

    if (own != "FIST") {
        list.append("FIST");
    }

    return list;
}

function NpcbMotion::loopKey() {
    return npc + "_" + getPlayerWeaponMode(npc);
}

function NpcbMotion::loopPrefix() {
    local list = variants();
    local key = loopKey();
    local index = (key in NpcbLoop) ? NpcbLoop[key] : 0;
    return list[index < list.len() ? index : 0];
}

function NpcbMotion::playLoop() {
    local loop = walk ? "WALKL" : "RUNL";
    local wanted = "S_" + loopPrefix() + loop;
    local now = getTickCount();

    if (getPlayerAni(npc) == wanted) {
        ani = wanted;
        aniSince = now;
        return;
    }

    if (ani == wanted && now - aniSince > 300) {
        local key = loopKey();
        local count = variants().len();
        NpcbLoop[key] <- ((key in NpcbLoop) ? NpcbLoop[key] + 1 : 1) % count;
        wanted = "S_" + loopPrefix() + loop;
    }

    if (ani != wanted) {
        ani = wanted;
        aniSince = now;
    }

    playAni(npc, wanted);
}

function NpcbMotion::stand() {
    land();
    if (!isPlayerCreated(npc)) {
        return;
    }

    stopAni(npc, "");
    playAni(npc, "S_" + loopPrefix() + "RUN");
}
