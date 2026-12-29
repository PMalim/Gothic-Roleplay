// What the server says about a trade between players.
CSharpProtocol.on(ExchangeInviteMessage, function(message) {
    exchangeInviteShow(message.player, message.seconds);
});

CSharpProtocol.on(ExchangeMessage, function(message) {
    local window = Ui.opened("player.exchange");
    if (message.player < 0) {
        if (window != null) {
            window.onClose = null;
            window.close();
        }

        return;
    }

    if (window == null) {
        exchangeInviteClose();
        Ui.closeAll();
        window = Ui.open("player.exchange");
    }

    window.tag.show(message);
});
