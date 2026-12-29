// Taking the mouse and the keys from the game while a window is open.
function Ui::updateCapture() {
    local wanted = activeWindow() != null;
    if (wanted == capturing) {
        return;
    }

    capturing = wanted;
    if (wanted) {
        _hadCursor = isCursorVisible();
        setCursorVisible(true);
        disableControls(true);
        return;
    }

    grabbed = null;
    setHover(null);
    setFocus(null);
    _down.clear();
    _repeatKey = -1;
    setCursorVisible(_hadCursor);
    disableControls(chatInputIsOpen());
}

function Ui::blockChat(on) {
    if (!("Chat" in getroottable())) {
        return;
    }

    if (on) {
        if (_chatWas == null) {
            _chatWas = Chat.visible;
        }

        if (_chatWas) {
            Chat.visible = false;
        }
    } else if (_chatWas != null) {
        if (_chatWas) {
            Chat.visible = true;
            Chat._calcPosition();
        }

        _chatWas = null;
    }
}
