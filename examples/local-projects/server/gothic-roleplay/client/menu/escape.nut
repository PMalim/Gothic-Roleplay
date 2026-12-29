// Takes the Esc key from the game and opens the own menu.
MenuEscape <- {
    nativeBag = false,
    keys = null,
    held = false,
    owned = false,
};

function menuOwnsEscape() {
    return !MenuEscape.nativeBag
        && !NpcbEditor.visible
        && !NpcbCam.on;
}

function menuTakeEscape() {
    disableLogicalKey(GAME_END, true);

    local keys = getLogicalKeyBinding(GAME_END);
    if (keys != null && keys.len() > 0) {
        MenuEscape.keys = keys;
        setLogicalKeyBinding(GAME_END, null);
    }

    MenuEscape.owned = true;
}

function menuGiveEscape() {
    setLogicalKeyBinding(GAME_END, MenuEscape.keys != null ? MenuEscape.keys : [KEY_ESCAPE]);
    disableLogicalKey(GAME_END, false);
    MenuEscape.owned = false;
}

function menuUpdateEscape() {
    local wanted = menuOwnsEscape();

    if (wanted && (!MenuEscape.owned || !isLogicalKeyDisabled(GAME_END))) {
        menuTakeEscape();
    } else if (!wanted && MenuEscape.owned) {
        menuGiveEscape();
    }
}

function menuEscapePressed() {
    if (MenuEscape.held) {
        return;
    }

    MenuEscape.held = true;
    if (Ui.isOpen() || chatInputIsOpen() || isConsoleOpen() || !menuOwnsEscape()) {
        return;
    }

    Ui.open("menu.main");
    Ui.holdKey(KEY_ESCAPE);
}

function menuEscapeReport() {
    local values = {
        nasze = @() MenuEscape.owned,
        wylaczone = @() isLogicalKeyDisabled(GAME_END),
        klawisze = @() getLogicalKeyBinding(GAME_END).len(),
        menu = @() typeof getActiveMenu() + " '" + getActiveMenu() + "'",
        skrzynia = @() MenuEscape.nativeBag,
        obiekt = @() typeof getPlayerInteractMob(heroId) + " " + getPlayerInteractMob(heroId),
        konsola = @() isConsoleOpen(),
    };

    foreach (name, read in values) {
        local text = "";
        try {
            text = read().tostring();
        } catch (error) {
            text = "blad: " + error;
        }

        chatPrint("Esc / " + name + ": " + text);
    }
}

addEventHandler("onInit", menuTakeEscape);
addEventHandler("onExit", menuGiveEscape);

addEventHandler("onOpenInventory", function() {
    MenuEscape.nativeBag = playerInventoryNativeAllowed();
});

addEventHandler("onCloseInventory", function() {
    MenuEscape.nativeBag = false;
});

addEventHandler("onCommand", function(command, params) {
    if (command == "esc") {
        cancelEvent();
        menuEscapeReport();
    }
});

addEventHandler(
    "onKeyDown",
    function(key) {
        if (key == KEY_ESCAPE && menuOwnsEscape()) {
            cancelEvent();
            menuEscapePressed();
        }
    },
    1
);

addEventHandler("onKeyUp", function(key) {
    if (key == KEY_ESCAPE) {
        MenuEscape.held = false;
    }
});

addEventHandler("onRender", function() {
    menuUpdateEscape();

    if (isKeyPressed(KEY_ESCAPE)) {
        menuEscapePressed();
    } else {
        MenuEscape.held = false;
    }
});
