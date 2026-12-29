// The question "do you want to trade". It takes neither the mouse nor the movement away: Y agrees, N refuses.
ExchangeYesKey <- KEY_Y;
ExchangeNoKey <- KEY_N;

ExchangeInvite <- {
    player = -1,
    from = 0,
    millis = 0,
};

function exchangeInviteFrom(id) {
    return id >= 0 && ExchangeInvite.player == id;
}

function exchangeInviteClose() {
    ExchangeInvite.player = -1;
    Ui.closeView("player.exchange.invite");
}

function exchangeInviteShow(id, seconds) {
    exchangeInviteClose();
    if (seconds <= 0 || playersGet(id) == null) {
        return;
    }

    ExchangeInvite.player = id;
    ExchangeInvite.from = getTickCount();
    ExchangeInvite.millis = seconds * 1000;
    Ui.open("player.exchange.invite", playersGet(id));
}

function exchangeInviteAnswer(isAccepted) {
    exchangeInviteClose();
    CSharpProtocol.send(ExchangeReplyMessage(isAccepted));
}

Ui.view("player.exchange.invite", function(data) {
    local person = data != null ? data : PlayerPerson(-1);
    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        frameless = true,
        safe = true,
        anchor = "top",
        y = 90,
        w = 400,
        padding = 0,
        scroll = "none",
    });

    local card = window.add(UiCard({ padding = 14, gap = 8, scroll = "none" }));
    local row = card.add(UiRow({ gap = 14, scroll = "none" }));
    row.add(PlayerListHead({ file = playerListFace(person), w = 64, h = 64 }));

    local text = row.add(UiPanel({ flex = 1, gap = 4, scroll = "none" }));
    text.add(UiText({ text = person.name(), color = UiTheme.flatTitle }));
    text.add(UiText({ text = tr("wants to trade with you"), color = UiTheme.flatText }));
    text.add(UiText({ text = tr("Y: agree    N: refuse"), color = UiTheme.flatDim }));

    window.tag = card.add(UiMeter({ max = 100.0, value = 100.0, h = 6 }));
    return window;
});

addEventHandler("onRender", function() {
    if (ExchangeInvite.player < 0) {
        return;
    }

    local passed = getTickCount() - ExchangeInvite.from;
    local window = Ui.opened("player.exchange.invite");
    if (passed >= ExchangeInvite.millis || window == null) {
        exchangeInviteClose();
        return;
    }

    window.tag.set({ value = 100.0 - passed * 100.0 / ExchangeInvite.millis });
});

addEventHandler("onKeyDown", function(key) {
    if (ExchangeInvite.player < 0 || (key != ExchangeYesKey && key != ExchangeNoKey) || playerFocusBlocked()) {
        return;
    }

    exchangeInviteAnswer(key == ExchangeYesKey);
    Ui.holdKey(key);
});
