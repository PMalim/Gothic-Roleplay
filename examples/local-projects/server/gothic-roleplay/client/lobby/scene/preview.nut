// Puts the shown look on the hero.
LobbyPreview <- { shown = null, hidden = null };

function lobbyPreviewReset() {
    LobbyPreview.shown = null;
    LobbyPreview.hidden = null;
}

function lobbyPreviewHide(on) {
    if (LobbyPreview.hidden != on) {
        LobbyPreview.hidden = on;
        setPlayerVisualAlpha(heroId, on ? 0.0 : 1.0);
    }
}

function lobbyPreviewDiffers(look, fields) {
    foreach (field in fields) {
        if (LobbyPreview.shown == null || LobbyPreview.shown[field] != look[field]) {
            return true;
        }
    }

    return false;
}

function lobbyPreviewShow(look) {
    lobbyPreviewHide(look == null);
    if (look == null) {
        return;
    }

    if (lobbyPreviewDiffers(look, ["female"])) {
        if (look.female) {
            applyPlayerOverlay(heroId, LobbyFemaleOverlay);
        } else {
            removePlayerOverlay(heroId, LobbyFemaleOverlay);
        }
    }

    if (lobbyPreviewDiffers(look, ["female", "skin", "head", "face"])) {
        setPlayerVisual(heroId, LobbyBodies[lobbySex(look)], look.skin, look.head, look.face);
        LobbyPreview.shown = null;
    }

    if (lobbyPreviewDiffers(look, ["height", "build"])) {
        local height = look.height / 100.0;
        setPlayerScale(heroId, height, height, height);
        setPlayerFatness(heroId, look.build / 100.0);
    }

    LobbyPreview.shown = clone look;
}
