// The bar of work in progress.
CraftProgress <- {
    title = "",
    from = 0,
    millis = 0,
};

Ui.view("player.crafting.progress", function(data) {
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
    card.add(UiText({ text = CraftProgress.title, align = "center", color = UiTheme.flatTitle }));
    window.tag = card.add(UiProgress({ max = 100.0, value = 0.0 }));
    card.add(UiText({
        text = tr("Move to stop"),
        align = "center",
        color = UiTheme.flatDim,
    }));

    return window;
});

function craftProgressShow(message) {
    Ui.closeView("player.crafting.progress");
    CraftProgress.title = message.title;
    if (message.title == "") {
        return;
    }

    if (message.amount > 1) {
        CraftProgress.title += " (" + message.number + " / " + message.amount + ")";
    }

    CraftProgress.from = getTickCount();
    CraftProgress.millis = message.millis;
    Ui.open("player.crafting.progress");
}

addEventHandler("onRender", function() {
    if (CraftProgress.title == "") {
        return;
    }

    local window = Ui.opened("player.crafting.progress");
    if (window != null) {
        local passed = getTickCount() - CraftProgress.from;
        window.tag.set({ value = uiMin(100.0, passed * 100.0 / CraftProgress.millis) });
    }
});
