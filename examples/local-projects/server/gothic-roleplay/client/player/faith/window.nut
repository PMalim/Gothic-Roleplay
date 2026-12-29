// Opens, refreshes and closes the window at a shrine.
Ui.view("player.shrine", function(data) {
    local window = menuWindow();
    window.tag = ShrineView(window);
    window.onRebuild = @(window) window.tag.message;
    window.onClose = @(window) CSharpProtocol.send(FaithActionMessage("close"));
    if (typeof data == "table") {
        window.tag.show(data);
    }

    return window;
});

CSharpProtocol.on(FaithMessage, function(message) {
    local window = Ui.opened("player.shrine");
    if (message.name == "") {
        if (window != null) {
            Ui.closeView("player.shrine");
        }

        return;
    }

    if (window == null) {
        if (Ui.isOpen()) {
            CSharpProtocol.send(FaithActionMessage("close"));
            return;
        }

        window = Ui.open("player.shrine");
    }

    window.tag.show(message);
});

addEventHandler("onRender", function() {
    local window = Ui.opened("player.shrine");
    if (window != null) {
        window.tag.tick();
    }
});
