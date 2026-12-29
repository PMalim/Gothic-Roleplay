// The state of the whole UI, its windows and redrawing.
Ui <- {
    scale = 1.0,
    userScale = 1.0,
    sizeClass = "large",
    width = 1920,
    height = 1080,
    windows = [],
    focus = null,
    hover = null,
    grabbed = null,
    popup = null,
    toasts = [],
    mouseX = 0,
    mouseY = 0,
    capturing = false,
    tooltipDelay = 500,
    _preview = null,
    _frame = null,
    _dirty = false,
    _restack = false,
    _focusAt = 0,
    _hoverAt = 0,
    _tip = null,
    _tipUsed = false,
    _down = {},
    _repeatKey = -1,
    _repeatAt = 0,
    _hadCursor = false,
    _chatWas = null,
    closingAll = false,
};

function Ui::invalidate(restack = false) {
    _dirty = true;
    if (restack) {
        _restack = true;
    }
}

function Ui::flush() {
    for (local pass = 0; _dirty && pass < 3; pass++) {
        _dirty = false;
        foreach (window in windows) {
            window.arrange();
        }

        if (popup != null) {
            popup.content.arrangePopup();
        }
    }

    if (!_restack) {
        return;
    }

    _restack = false;
    foreach (window in windows) {
        window.raise();
    }

    if (popup != null) {
        popup.content.raise();
    }

    if (_frame != null) {
        _frame.raise();
    }

    foreach (toast in toasts) {
        toast.raise();
    }

    if (_tip != null) {
        _tip.raise();
    }
}

function Ui::activeWindow() {
    for (local i = windows.len() - 1; i >= 0; i--) {
        if (windows[i].capture) {
            return windows[i];
        }
    }

    return null;
}

function Ui::modalWindow() {
    for (local i = windows.len() - 1; i >= 0; i--) {
        if (windows[i].modal) {
            return windows[i];
        }
    }

    return null;
}

function Ui::isOpen() {
    return activeWindow() != null;
}

function Ui::closeAll() {
    closingAll = true;
    closePopup();
    foreach (window in clone windows) {
        if (window.capture) {
            window.close();
        }
    }

    closingAll = false;
}
