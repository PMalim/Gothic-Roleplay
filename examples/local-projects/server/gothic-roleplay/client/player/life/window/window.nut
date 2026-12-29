// Opens, refreshes and closes the window of a place.
Ui.view("player.life", function(data) {
    local window = menuWindow();
    window.tag = LifeWindowView(window);
    window.onClose = @(window) lifeChestLeave();
    return window;
});

CSharpProtocol.on(LifeWindowMessage, function(message) {
    if (message.title == "") {
        Ui.closeView("player.life");
        return;
    }

    local window = Ui.opened("player.life");
    if (window == null) {
        if (Ui.isOpen()) {
            return;
        }

        window = Ui.open("player.life");
    }

    window.tag.show(message);
    lifeChestKneel(message.window);
});
