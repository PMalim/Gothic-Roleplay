// Keys and characters go to the focused element.
UiRepeating <- [KEY_LEFT, KEY_RIGHT, KEY_UP, KEY_DOWN, KEY_BACK, KEY_DELETE, KEY_PRIOR, KEY_NEXT];

function Ui::shift() {
    return isKeyPressed(KEY_LSHIFT) || isKeyPressed(KEY_RSHIFT);
}

function Ui::ctrl() {
    return isKeyPressed(KEY_LCONTROL) || isKeyPressed(KEY_RCONTROL);
}

function Ui::keyboardBusy() {
    return !capturing || chatInputIsOpen() || isConsoleOpen();
}

function Ui::keyDown(code) {
    if (keyboardBusy()) {
        return;
    }

    if (code == KEY_ESCAPE) {
        cancelEvent();
    }

    if (code in _down) {
        return;
    }

    _down[code] <- true;
    if (UiRepeating.find(code) != null) {
        _repeatKey = code;
        _repeatAt = getTickCount() + 400;
    }

    pressKey(code);
}

function Ui::holdKey(code) {
    _down[code] <- true;
}

function Ui::pressKey(code) {
    dismissTip();
    if (code == KEY_ESCAPE) {
        if (popup != null) {
            closePopup();
            return;
        }

        if (typing()) {
            if (focus.escape()) {
                return;
            }

            setFocus(null);
            return;
        }

        local window = activeWindow();
        if (window != null && window.closable) {
            window.close();
        }

        return;
    }

    if (popup != null) {
        if (!popup.content.key(code) && focus != null && focus.wantsText) {
            focus.key(code);
        }

        return;
    }

    if (focus != null && focus.wantsKeys) {
        focus.key(code);
        return;
    }

    if (code == KEY_TAB) {
        moveFocus(shift() ? -1 : 1);
        return;
    }

    if (focus != null && focus.key(code)) {
        return;
    }

    if (code != KEY_RETURN && code != KEY_NUMPADENTER) {
        return;
    }

    local window = activeWindow();
    local button = window != null ? window.primaryButton() : null;

    if (button != null) {
        button.click();
    }
}

function Ui::keyUp(code) {
    if (code in _down) {
        delete _down[code];
    }

    if (_repeatKey == code) {
        _repeatKey = -1;
    }
}

function Ui::keyInput(code) {
    if (keyboardBusy() || focus == null) {
        return;
    }

    if (getTickCount() - _focusAt < 40) {
        return;
    }

    if (code in UiPolish) {
        code = UiPolish[code];
    }

    code = code & 0xFF;
    if (code >= 32 && code != 127) {
        focus.character(code);
    }
}

function Ui::repeatKeys(now) {
    foreach (code in _down.keys()) {
        if (!isKeyPressed(code)) {
            keyUp(code);
        }
    }

    if (_repeatKey < 0 || now < _repeatAt) {
        return;
    }

    _repeatAt = now + 40;
    pressKey(_repeatKey);
}
