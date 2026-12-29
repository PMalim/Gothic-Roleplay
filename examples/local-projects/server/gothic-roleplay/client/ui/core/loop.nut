// Events of the game that drive the UI.
function Ui::update() {
    if (windows.len() == 0 && toasts.len() == 0 && popup == null && _frame == null) {
        return;
    }

    local now = getTickCount();
    if (capturing) {
        if (!isControlsDisabled()) {
            disableControls(true);
        }

        local wantsPointer = activeWindow().pointer;
        if (isCursorVisible() != wantsPointer) {
            setCursorVisible(wantsPointer);
        }

        if (typing()) {
            blockChat(true);
        }

        flush();
        if (grabbed != null && !isMouseBtnPressed(MOUSE_BUTTONLEFT)) {
            mouseUp();
        }

        moveMouse();
        if (keyboardBusy()) {
            _down.clear();
            _repeatKey = -1;
        } else {
            repeatKeys(now);
        }

        if (
            hover != null
            && hover.tooltip != ""
            && grabbed == null
            && popup == null
            && _tip == null
            && !_tipUsed
            && now - _hoverAt > tooltipDelay
        ) {
            showTip(hover.tooltip);
        }

        if (focus != null && focus.wantsText) {
            focus.blink(now);
        }
    }

    uiToastUpdate(now);
    flush();
}

addEventHandler(
    "onInit",
    function() {
        local saved = uiStored("scale");
        if (saved != null) {
            Ui.userScale = uiClamp(saved.tofloat(), 0.75, 2.0);
        }

        Ui.measureScreen();
    },
    10
);

addEventHandler(
    "onChangeResolution",
    function() {
        Ui.closePopup();
        Ui.measureScreen();
    },
    10
);

addEventHandler(
    "onRender",
    function() {
        Ui.update();
    },
    10
);

addEventHandler(
    "onMouseDown",
    function(button) {
        if (button == MOUSE_BUTTONLEFT) {
            Ui.mouseDown();
        }
    },
    10
);

addEventHandler(
    "onMouseUp",
    function(button) {
        if (button == MOUSE_BUTTONLEFT) {
            Ui.mouseUp();
        }
    },
    10
);

addEventHandler(
    "onMouseWheel",
    function(direction) {
        Ui.mouseWheel(direction);
    },
    10
);

addEventHandler(
    "onKeyDown",
    function(key) {
        Ui.keyDown(key);
    },
    10
);

addEventHandler(
    "onKeyUp",
    function(key) {
        Ui.keyUp(key);
    },
    10
);

addEventHandler(
    "onKeyInput",
    function(key, character) {
        Ui.keyInput(character);
    },
    10
);

addEventHandler(
    "onPaste",
    function(text) {
        if (Ui.keyboardBusy() || !Ui.typing()) {
            return;
        }

        cancelEvent();
        Ui.focus.paste(text);
    },
    10
);
