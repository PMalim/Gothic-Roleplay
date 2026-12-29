// Opens the trade window and refreshes it when the inventory changes.
Ui.view("player.exchange", function(data) {
    local window = menuWindow({ modal = true });
    window.tag = ExchangeView(window);
    if (data != null) {
        window.tag.show(data);
    }

    window.onRebuild = @(window) window.tag.message;
    window.onClose = @(window) CSharpProtocol.send(ExchangeLeaveMessage());
    return window;
});

addEventHandler("onRender", function() {
    local window = Ui.opened("player.exchange");
    if (window != null && getTickCount() >= window.tag.refreshAt) {
        window.tag.refresh();
    }
});
