// Opens the trade window and refreshes it when the inventory changes.
Ui.view("dialogue.trade", function(data) {
    local window = menuWindow({ modal = true });
    window.tag = TradeView(window);

    window.onClose = function(window) {
        local stage = dialogueStage();
        if (stage != null) {
            stage.answered();
            Ui.setFocus(stage);
        }
    };

    return window;
});

addEventHandler("onRender", function() {
    local window = Ui.opened("dialogue.trade");
    if (window != null && getTickCount() >= window.tag.refreshAt) {
        window.tag.refresh();
    }
});
