// Active bonuses and the time they have left.
PlayerBonuses <- {
    active = [],
    refreshAt = 0,
    refreshEvery = 250,
};

function playerBonusTime(millis) {
    local seconds = uiMax(0, (millis + 999) / 1000);
    return format("%d:%02d", seconds / 60, seconds % 60);
}

function playerBonusesShow() {
    Ui.closeView("player.bonuses");
    if (PlayerBonuses.active.len() > 0 && !Ui.isOpen()) {
        Ui.open("player.bonuses");
    }
}

function playerBonusesRefresh(now) {
    local window = Ui.opened("player.bonuses");
    if ((window != null) == Ui.isOpen()) {
        playerBonusesShow();
    } else if (window != null) {
        window.tag.refresh(now);
    }
}

CSharpProtocol.on(BonusesMessage, function(message) {
    local now = getTickCount();
    PlayerBonuses.active = [];

    foreach (i, icon in message.icons) {
        PlayerBonuses.active.append({
            instance = message.items[i],
            icon = playerBonusIcon(icon),
            name = message.names[i],
            parts = playerBonusParts(message.parts[i]),
            until = now + message.millis[i],
            stacks = message.stacks[i],
            harmful = message.harmful[i],
        });
    }

    playerBonusesShow();
});

addEventHandler("onRender", function() {
    local now = getTickCount();
    if (PlayerBonuses.active.len() == 0 || now < PlayerBonuses.refreshAt) {
        return;
    }

    PlayerBonuses.refreshAt = now + PlayerBonuses.refreshEvery;
    playerBonusesRefresh(now);
});
