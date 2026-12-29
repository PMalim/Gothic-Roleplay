// The place where the character stands during choosing and creating.
LobbyStage <- { on = false, watched = false, look = null, dayHour = 13, checkedAt = 0 };

function lobbyStageStart() {
    LobbyStage.on = false;
    LobbyStage.look = null;
    LobbyStage.checkedAt = 0;
    lobbyStageWatch(true);
}

// The prologue borrows the frozen player and the camera and gives them back to lobbyStageEnd.
function lobbyStageWatch(on) {
    if (LobbyStage.watched == on) {
        return;
    }

    LobbyStage.watched = on;
    if (on) {
        addEventHandler("onRender", lobbyStageFrame);
    } else {
        removeEventHandler("onRender", lobbyStageFrame);
    }
}

function lobbyStageTake() {
    LobbyStage.on = true;
    clearMultiplayerMessages();
    lobbyPreviewReset();
    lobbyPlaceLeave(false);
    lobbyCameraReset();
    Camera.modeChangeEnabled = false;
    Camera.movementEnabled = false;
    setFreeze(true);
}

function lobbyStageShow(look, shot) {
    lobbyPlaceLeave(false);
    LobbyStage.look = look;
    if (LobbyStage.on) {
        lobbyPreviewShow(look);
        lobbyCameraShoot(shot);
    } else {
        LobbyCamera.shot = shot;
    }
}

function lobbyStageDaylight() {
    local now = getTime();
    if (now.hour < LobbyStage.dayHour - 2 || now.hour > LobbyStage.dayHour + 2) {
        setTime(LobbyStage.dayHour, 0, now.day);
    }
}

function lobbyStageFrame() {
    if (!isPlayerCreated(heroId)) {
        return;
    }

    if (!LobbyStage.on) {
        local shot = LobbyCamera.shot;
        lobbyStageTake();
        LobbyCamera.shot = shot;
        lobbyPreviewShow(LobbyStage.look);
    }

    if (getTickCount() >= LobbyStage.checkedAt) {
        LobbyStage.checkedAt = getTickCount() + 1000;
        lobbyStageDaylight();
        if (!Ui.isOpen()) {
            lobbyShow(Lobby.page, Lobby.data);
        }
    }

    local height = LobbyStage.look != null ? LobbyStage.look.height / 100.0 : 1.0;
    lobbyPlaceHold(height);
    lobbyCameraFrame(height);
}

function lobbyStageEnd(hour, minute) {
    lobbyStageWatch(false);
    LobbyStage.look = null;
    setTime(hour, minute, getTime().day);

    if (LobbyStage.on) {
        LobbyStage.on = false;
        setPlayerVisualAlpha(heroId, 1.0);
        Camera.modeChangeEnabled = true;
        Camera.movementEnabled = true;
        setFreeze(false);
    }
}
