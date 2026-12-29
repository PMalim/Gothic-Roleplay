// Opens the own inventory instead of the one of the game.
PlayerInventory <- {
    refreshEvery = 200,
    refreshAt = 0,
    held = -1,
};

function playerInventoryWindow() {
    local window = Ui.opened("player.inventory");
    return window != null && window.isOpen() ? window : null;
}

function playerInventoryOnTop() {
    local window = playerInventoryWindow();
    return window != null && Ui.activeWindow() == window && Ui.popup == null && !Ui.typing();
}

function playerInventoryBlocked() {
    return Ui.isOpen()
        || NpcbEditor.visible
        || NpcbCam.on
        || isPlayerDead(heroId) != false;
}

function playerInventoryKeys() {
    local keys = getLogicalKeyBinding(GAME_INVENTORY);
    return keys != null && keys.len() > 0 ? keys : [KEY_TAB];
}

function playerInventoryToggle(key) {
    if (playerInventoryWindow() != null) {
        if (playerInventoryOnTop()) {
            Ui.closeView("player.inventory");
        }

        return;
    }

    if (!playerInventoryBlocked()) {
        Ui.open("player.inventory");
        Ui.holdKey(key);
    }
}

function playerUsesMob() {
    local mob = getPlayerInteractMob(heroId);
    if (typeof mob != "userpointer") {
        return false;
    }

    local text = "" + mob;
    foreach (digit in split(text.toupper(), "X").top()) {
        if (digit != '0' && digit != ')') {
            return true;
        }
    }

    return false;
}

function playerInventoryNativeAllowed() {
    if (playerUsesMob()) {
        return true;
    }

    local target = getFocusNpc();
    // Unconscious players keep their things: only bodies of NPCs can be searched.
    return target != null && target >= 0 && !playersIs(target) && isPlayerDead(target) == true;
}

addEventHandler("onInit", function() {
    disableLogicalKey(GAME_INVENTORY, true);
});

addEventHandler("onOpenInventory", function() {
    if (!playerInventoryNativeAllowed()) {
        cancelEvent();
    }
});

addEventHandler(
    "onKeyDown",
    function(key) {
        if (chatInputIsOpen() || isConsoleOpen()) {
            return;
        }

        if (playerInventoryKeys().find(key) != null) {
            if (PlayerInventory.held != key) {
                PlayerInventory.held = key;
                playerInventoryToggle(key);
            }

            return;
        }

        if (playerInventoryOnTop() && Ui.focus == null) {
            playerInventoryWindow().tag.key(key);
        }
    },
    5
);

addEventHandler("onMouseDown", function(button) {
    if (button == MOUSE_BUTTONRIGHT && playerInventoryOnTop() && Ui.hover instanceof UiFlatItem) {
        playerInventoryWindow().tag.actOn(Ui.hover);
    }
});

addEventHandler("onKeyUp", function(key) {
    if (PlayerInventory.held == key) {
        PlayerInventory.held = -1;
    }
});

addEventHandler("onPlayerDead", function(id) {
    if (id == heroId) {
        Ui.closeView("player.inventory");
    }
});

addEventHandler("onRender", function() {
    if (PlayerInventory.held != -1 && !isKeyPressed(PlayerInventory.held)) {
        PlayerInventory.held = -1;
    }

    local now = getTickCount();
    if (now < PlayerInventory.refreshAt) {
        return;
    }

    PlayerInventory.refreshAt = now + PlayerInventory.refreshEvery;
    local window = playerInventoryWindow();

    if (window != null) {
        window.tag.refresh();
    }
});
