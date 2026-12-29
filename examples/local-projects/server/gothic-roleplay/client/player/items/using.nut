// Work with a tool or at a station goes on until the player tries to move. Food and potions end by themselves.
ItemWork <- {
    lasting = false,
    moves = [GAME_UP, GAME_DOWN, GAME_LEFT, GAME_RIGHT, GAME_STRAFELEFT, GAME_STRAFERIGHT, GAME_SMOVE],
    // The body stands, so something else has taken the place of the work.
    idle = ["S_RUN", "S_WALK"],
    idleSince = 0,
    patience = 1500,
};

function itemWorkStarted(lasting) {
    ItemWork.lasting = lasting;
    ItemWork.idleSince = 0;
    if (lasting) {
        Ui.closeView("player.inventory");
    }
}

function itemWorkMoves() {
    foreach (move in ItemWork.moves) {
        local keys = getLogicalKeyBinding(move);
        if (keys == null) {
            continue;
        }

        foreach (key in keys) {
            if (isKeyPressed(key)) {
                return true;
            }
        }
    }

    return false;
}

function itemWorkLost(now) {
    if (!FieldSoil.working || ItemWork.idle.find(getPlayerAni(heroId)) == null) {
        ItemWork.idleSince = 0;
        return false;
    }

    if (ItemWork.idleSince == 0) {
        ItemWork.idleSince = now;
    }

    return now - ItemWork.idleSince >= ItemWork.patience;
}

// Everything disappears here at once; the server tells the others.
function itemWorkStop() {
    ItemWork.lasting = false;
    CSharpProtocol.send(ItemStopMessage());
    itemHandHide();
    fieldWorkLeave();
    if (craftIsWorking()) {
        // The game holds the hero at the station, so it also has to let them go.
        craftWorkLeave();
        return;
    }

    stopAni(heroId, "");
    playAni(heroId, "S_RUN");
}

addEventHandler("onRender", function() {
    if (!ItemWork.lasting) {
        return;
    }

    if ((!playerFocusBlocked() && itemWorkMoves()) || itemWorkLost(getTickCount())) {
        itemWorkStop();
    }
});
