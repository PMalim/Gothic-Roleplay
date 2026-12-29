// The key of the character window.
CharacterKey <- KEY_B;

addEventHandler("onInit", function() {
    disableLogicalKey(GAME_SCREEN_STATUS, true);
});

addEventHandler("onKeyDown", function(key) {
    if (key != CharacterKey) {
        return;
    }

    local window = Ui.opened("player.character");
    if (window != null && Ui.activeWindow() == window && Ui.focus == null) {
        window.close();
        return;
    }

    if (!playerFocusBlocked()) {
        Ui.open("player.character");
        Ui.holdKey(key);
    }
});
