// Keys, commands and messages of the chat. The window itself is in chat/window.
ChatOpenKey <- KEY_T;
ChatHideKey <- KEY_F7;
ChatMain <- { view = null };

function chatView() {
    if (ChatMain.view == null) {
        ChatMain.view = ChatView();
    }

    return ChatMain.view;
}

function chatIsTyping() {
    return ChatMain.view != null && ChatMain.view.isTyping();
}

function chatIsShown() {
    return chatView().isShown();
}

function chatShow(on) {
    chatView().show(on);
}

function chatPrint(text, color = null) {
    chatView().announce(text, color != null ? color : UiTheme.text);
}

function chatPrintPlayer(id, text, color, verb = "", channel = 0) {
    local name = getPlayerName(id);
    local tint = getPlayerColor(id);

    local number = ChatChannels[channel].showsId ? " [" + id + "]" : "";

    chatView().hear(
        channel,
        id == heroId,
        text,
        color,
        (name != null ? name : "?") + number + verb + ": ",
        tint != null ? [tint.r, tint.g, tint.b, 255] : color
    );
}

function chatTurnTab(key) {
    if ((key != KEY_PRIOR && key != KEY_NEXT) || chatBlocked() || !chatIsShown()) {
        return false;
    }

    chatView().cycleChannel(key == KEY_PRIOR ? -1 : 1);
    return true;
}

function chatBlocked() {
    return Ui.isOpen()
        || NpcbEditor.visible
        || NpcbCam.on
        || chatInputIsOpen()
        || isConsoleOpen();
}

addEventHandler("onKeyDown", function(key) {
    if (chatTurnTab(key)) {
        return;
    }

    if (key != ChatOpenKey && key != ChatHideKey || chatBlocked()) {
        return;
    }

    if (key == ChatHideKey) {
        chatShow(!chatIsShown());
        return;
    }

    chatView().start();
    if (chatIsTyping()) {
        Ui.holdKey(key);
    }
});

addEventHandler("onPlayerMessage", function(id, r, g, b, message) {
    local color = [r, g, b, 255];
    message = message.tostring();

    if (id != null && id >= 0) {
        chatPrintPlayer(id, message, color);
    } else {
        chatPrint(message, color);
    }
});

addEventHandler("onCommand", function(command, params) {
    if (command == "chatclear") {
        cancelEvent();
        chatView().log.wipe();
    }
});

addEventHandler("onRender", function() {
    if (ChatMain.view != null) {
        ChatMain.view.update(getTickCount());
    }
});
