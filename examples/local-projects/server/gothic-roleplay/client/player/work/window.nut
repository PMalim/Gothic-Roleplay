// The state of the soil during work in a field.
Ui.view("player.work", function(data) {
    local window = UiWindow({
        capture = false,
        closable = false,
        movable = false,
        frameless = true,
        safe = true,
        anchor = "bottom",
        y = 120,
        w = 320,
        padding = 0,
        scroll = "none",
    });

    local card = window.add(UiCard({ padding = 10, gap = 6, scroll = "none" }));
    window.tag = {
        title = card.add(UiText({ text = "", align = "center", color = UiTheme.flatText })),
        soil = card.add(UiProgress({ max = 100.0, value = 0.0, file = UiTheme.texBarStamina })),
        state = card.add(UiText({ text = "", align = "center", color = UiTheme.flatText })),
        growth = card.add(UiText({ text = "", align = "center", color = UiTheme.flatText })),
        round = card.add(UiProgress({ max = 100.0, value = 0.0 })),
        hint = card.add(UiText({ text = tr("Move to stop"), align = "center", color = UiTheme.flatText })),
    };

    return window;
});

function fieldWorkShow() {
    local window = Ui.opened("player.work");
    if (window == null) {
        window = Ui.open("player.work");
    }

    local state = fieldSoilState(FieldSoil.soil);
    local parts = window.tag;
    parts.title.set({ text = FieldSoil.title });
    parts.soil.set({ value = FieldSoil.soil.tofloat(), text = FieldSoil.soil + " / 100" });
    parts.state.set({ text = state.title });
    parts.growth.set({ text = fieldSoilGrowth(FieldSoil.growth) });
}

function fieldWorkLeave() {
    if (FieldSoil.working) {
        FieldSoil.working = false;
        FieldSoil.leaving = true;
    }

    Ui.closeView("player.work");
}

CSharpProtocol.on(FieldSoilMessage, function(message) {
    if (message.title == "") {
        FieldSoil.leaving = false;
        if (FieldSoil.working) {
            FieldSoil.working = false;
            FieldSoil.endedAt = getTickCount();
        }

        return;
    }

    if (FieldSoil.leaving) {
        return;
    }

    FieldSoil.title = message.title;
    FieldSoil.soil = message.soil;
    FieldSoil.growth = message.growth;
    FieldSoil.round = uiMax(1, message.round);
    FieldSoil.roundFrom = getTickCount() - (message.round - message.left);
    FieldSoil.working = true;
    fieldWorkShow();
});

addEventHandler("onRender", function() {
    local window = Ui.opened("player.work");
    if (window == null) {
        return;
    }

    local now = getTickCount();
    if (!FieldSoil.working) {
        window.tag.round.set({ value = 0.0 });
        if (now - FieldSoil.endedAt > FieldSoil.stay) {
            Ui.closeView("player.work");
        }

        return;
    }

    window.tag.round.set({ value = uiMin(100.0, (now - FieldSoil.roundFrom) * 100.0 / FieldSoil.round) });
});
