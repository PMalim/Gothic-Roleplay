// The key of the journal.
MissionKey <- KEY_L;

addEventHandler("onInit", function() {
    disableLogicalKey(GAME_SCREEN_LOG, true);
});

addEventHandler("onKeyDown", function(key) {
    if (key != MissionKey) {
        return;
    }

    local window = Ui.opened("player.missions");
    if (window != null && Ui.activeWindow() == window) {
        window.close();
        return;
    }

    if (!playerFocusBlocked()) {
        Ui.open("player.missions");
        Ui.holdKey(key);
    }
});
