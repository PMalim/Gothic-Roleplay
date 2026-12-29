// Gothic forgets that an NPC uses a tool when the NPC changes its host or is streamed in again: the tool stays
// in the hand, but the body only stands. This loop starts the work animation again (docs/gothic-roleplay.md).
NpcbWork <- {
    schemes = ["RAKE", "BROOM", "LUTE"],
    slots = ["ZS_RIGHTHAND", "ZS_LEFTHAND"],
    resting = ["S_RUN", "S_WALK", ""],
    checkEvery = 250,
    patience = 800,
    // Putting a tool away takes an animation, and its end takes the tool from the hand. Whoever has not managed by then
    // loses it at once.
    putAwayTime = 2200,
    putAwayStart = 400,
    forgotten = 1500,
    checkAt = 0,
    idleSince = {},
    heldSince = {},
};

function npcbWorkTool(npc) {
    local item = npc.interactItem;
    if (item != null) {
        return item;
    }

    foreach (slot in NpcbWork.slots) {
        item = npc.getSlotItem(slot);
        if (item != null) {
            return item;
        }
    }

    return null;
}

function npcbWorkScheme(item) {
    local scheme = item != null ? item.scemeName.toupper() : "";
    return NpcbWork.schemes.find(scheme) != null ? scheme : "";
}

function npcbWorkRests(id, scheme) {
    local animation = getPlayerAni(id);
    return animation != null
        && (NpcbWork.resting.find(animation) != null || animation == "S_" + scheme + "_S0");
}

function npcbWorkDrop(npc, item) {
    foreach (slot in NpcbWork.slots) {
        local held = npc.getSlotItem(slot);
        if (held != null && npcbWorkScheme(held) != "") {
            npc.removeFromSlot(slot, false, true);
        }
    }

    try {
        npc.interactItemCurrentState = -1;
        npc.interactItemTargetState = -1;
        npc.setInteractItem(null);
        // It has to have the tool for the next time.
        if (npc.isInInv(item) == null) {
            npc.putInInv(item);
        }
    } catch (error) {
        print("NPC keeps a tool: " + error);
    }
}

// Called by a walk before the first step. True: the hands are free and it may go.
function npcbWorkPutAway(id, waited) {
    local pointer = getPlayerPtr(id);
    if (pointer == null) {
        return true;
    }

    local npc = Npc(pointer);
    local item = npcbWorkTool(npc);
    if (npcbWorkScheme(item) == "") {
        return true;
    }

    local isIdle = waited >= NpcbWork.putAwayStart && NpcbWork.resting.find(getPlayerAni(id)) != null;
    if (!isIdle && waited < NpcbWork.putAwayTime) {
        return false;
    }

    npcbWorkDrop(npc, item);
    return true;
}

// The body does something else, e.g. stands guard, and the tool is still in the hand.
function npcbWorkForgotten(id, npc, item, scheme, now, before) {
    local animation = getPlayerAni(id);
    if (animation == null || animation.find("_" + scheme + "_") != null || NpcbWork.resting.find(animation) != null) {
        return;
    }

    local since = id in before ? before[id] : now;
    if (now - since < NpcbWork.forgotten) {
        NpcbWork.heldSince[id] <- since;
        return;
    }

    npcbWorkDrop(npc, item);
}

function npcbWorkMayMove(id) {
    return id != heroId
        && isRemoteNpc(id)
        && isNpcHosted(id)
        && !isPlayerDead(id)
        && getPlayerWeaponMode(id) == 0
        && !(Ui.isOpen() && getFocusNpc() == id);
}

function npcbWorkResume(id, npc, item, scheme) {
    // With the state known again Gothic can also put the tool away.
    if (npc.interactItem == null) {
        npc.setInteractItem(item);
    }

    npc.interactItemCurrentState = 1;
    npc.interactItemTargetState = 1;
    playAni(id, "S_" + scheme + "_S1");
}

function npcbWorkCheck(id, now, before, held) {
    if (!npcbWorkMayMove(id)) {
        return;
    }

    local pointer = getPlayerPtr(id);
    if (pointer == null) {
        return;
    }

    local npc = Npc(pointer);
    local item = npcbWorkTool(npc);
    local scheme = npcbWorkScheme(item);
    if (scheme == "") {
        return;
    }

    if (!npcbWorkRests(id, scheme)) {
        npcbWorkForgotten(id, npc, item, scheme, now, held);
        return;
    }

    local since = id in before ? before[id] : now;
    if (now - since < NpcbWork.patience) {
        NpcbWork.idleSince[id] <- since;
        return;
    }

    npcbWorkResume(id, npc, item, scheme);
}

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (now < NpcbWork.checkAt) {
        return;
    }

    NpcbWork.checkAt = now + NpcbWork.checkEvery;
    local before = NpcbWork.idleSince;
    NpcbWork.idleSince = {};
    local held = NpcbWork.heldSince;
    NpcbWork.heldSince = {};

    foreach (id in getStreamedPlayers()) {
        npcbWorkCheck(id, now, before, held);
    }
});
