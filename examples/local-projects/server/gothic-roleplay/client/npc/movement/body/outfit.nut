// In the game equipping works like a switch, so an order that comes twice takes the thing off and still counts as done.
// The server says what an NPC of this client wears, and here one that has lost its armor or weapon gets it back.
NpcbOutfit <- {
    checkEvery = 500,
    patience = 1500,
    // The game may refuse a thing for good, so the tries end.
    tries = 5,
    checkAt = 0,
    worn = {},
};

function npcbOutfitWear(id, instance) {
    print("NPC " + getPlayerName(id) + " (" + id + ") has lost " + instance + ", putting it on again.");
    local item = Item(instance);
    if (!equipItem(id, item)) {
        giveItem(id, item, 1);
        equipItem(id, item);
    }
}

function npcbOutfitPart(instance, read) {
    return { instance = instance, read = read, since = null, tries = 0 };
}

function npcbOutfitCheckPart(id, part, now) {
    if (part.instance == "" || part.tries >= NpcbOutfit.tries || part.read(id) != null) {
        part.since = null;
        return;
    }

    if (part.since == null) {
        part.since = now;
        return;
    }

    if (now - part.since >= NpcbOutfit.patience) {
        part.since = null;
        part.tries++;
        npcbOutfitWear(id, part.instance);
    }
}

function npcbOutfitCheck(id, parts, now) {
    if (!isPlayerCreated(id) || !isPlayerStreamed(id) || !isNpcHosted(id) || isPlayerDead(id)) {
        return;
    }

    npcbOutfitCheckPart(id, parts.armor, now);
    // The game equips a weapon only with empty hands.
    if (getPlayerWeaponMode(id) == WEAPONMODE_NONE) {
        npcbOutfitCheckPart(id, parts.weapon, now);
    }
}

CSharpProtocol.on(NpcOutfitMessage, function(message) {
    NpcbOutfit.worn[message.npc] <- {
        armor = npcbOutfitPart(message.armor, @(id) getPlayerArmor(id)),
        weapon = npcbOutfitPart(message.weapon, @(id) getPlayerMeleeWeapon(id)),
    };
});

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (now < NpcbOutfit.checkAt) {
        return;
    }

    NpcbOutfit.checkAt = now + NpcbOutfit.checkEvery;
    foreach (id, parts in NpcbOutfit.worn) {
        npcbOutfitCheck(id, parts, now);
    }
});

addEventHandler("onPlayerDestroy", function(id) {
    if (id in NpcbOutfit.worn) {
        delete NpcbOutfit.worn[id];
    }
});
