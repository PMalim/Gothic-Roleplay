// From the beginning of typing to sending the message.
function ChatView::isTyping() {
    return window.capture;
}

function ChatView::start() {
    if (isTyping() || !isShown()) {
        return;
    }

    chatHistoryReset();
    window.capture = true;
    entry.visible = true;
    log.quiet = false;
    Ui.updateCapture();
    Ui.invalidate(true);
    Ui.flush();
    Ui.setFocus(input);
    chatGesturesStart(getTickCount());
}

function ChatView::stop() {
    if (!isTyping()) {
        return;
    }

    window.capture = false;
    input.setText("");
    entry.visible = false;
    rest(log);
    Ui.setFocus(null);
    Ui.updateCapture();
    Ui.invalidate();
}

function ChatView::send(text) {
    text = strip(text);
    stop();

    if (text == "") {
        return;
    }

    chatHistoryAdd(text);
    if (text[0] != '/') {
        CSharpProtocol.send(SpeechMessage(mode.id, text));
        return;
    }

    chatInputOpen();
    chatInputSetText(text);
    chatInputSend();
}

function ChatView::update(now) {
    log.animate(now);
    if (!isTyping()) {
        return;
    }

    if (Ui.focus == null && Ui.activeWindow() == window) {
        Ui.setFocus(input);
    }

    log.holdEdge(now);
    chatGesturesUpdate(now);
}
