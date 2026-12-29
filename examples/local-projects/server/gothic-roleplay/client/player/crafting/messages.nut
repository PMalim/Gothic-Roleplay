// What the server says about crafting.
CSharpProtocol.on(CraftStationsMessage, function(message) {
    CraftStations.schemes = {};
    foreach (scheme in message.schemes) {
        CraftStations.schemes[scheme] <- true;
    }
});

CSharpProtocol.on(CraftMessage, function(message) {
    CraftWork.leaveAt = 0;
    local window = Ui.opened("player.crafting");
    if (window == null) {
        if (Ui.isOpen()) {
            return;
        }

        window = Ui.open("player.crafting");
    }

    window.tag.show(message);
});

CSharpProtocol.on(CraftProgressMessage, function(message) {
    if (message.title != "") {
        // The hero goes on working, only without the window.
        Crafting.isStarting = true;
        Ui.closeView("player.crafting");
        Crafting.isStarting = false;
    } else {
        CraftWork.leaveAt = getTickCount() + CraftNextWait;
    }

    craftProgressShow(message);
});
