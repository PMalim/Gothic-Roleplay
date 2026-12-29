// A window: opening, closing and its options.
class UiWindow extends UiPanel {
    title = "";
    id = "";
    anchor = "";
    x = null;
    y = null;
    safe = false;
    movable = true;
    closable = true;
    resizable = false;
    modal = false;
    frameless = false;
    capture = true;
    // No: the window takes the keys and the mouse, but the arrow is hidden, e.g. during a scene.
    pointer = true;
    minW = 160;
    minH = 80;
    onClose = null;
    onRebuild = null;

    back = null;
    bar = null;
    caption = null;
    cross = null;
    veil = null;
    grip = null;
    _mode = "";
    _dx = 0;
    _dy = 0;
    _open = false;
    _fx = null;
    _fy = null;

    constructor(options = null) {
        padding = UiTheme.padding;
        w = 420;
        interactive = true;
        base.constructor(options);
    }

    function show() {
        if (destroyed) {
            throw "UI: the window is closed (close); use hide to show it again later";
        }

        if (_open) {
            toFront();
            return this;
        }

        _open = true;
        visible = true;
        restore();
        Ui.closePopup();
        Ui.setFocus(null);
        Ui.windows.append(this);
        Ui.invalidate(true);
        Ui.updateCapture();
        return this;
    }

    function hide() {
        if (!_open) {
            return;
        }

        _open = false;
        visible = false;

        if (Ui.popup != null && Ui.popup.owner != null && Ui.popup.owner.root() == this) {
            Ui.closePopup();
        }

        local index = Ui.windows.find(this);
        if (index != null) {
            Ui.windows.remove(index);
        }

        conceal();
        Ui.updateCapture();
    }

    function isOpen() {
        return _open;
    }

    function close() {
        if (destroyed) {
            return;
        }

        local callback = onClose;
        onClose = null;
        hide();

        if (callback != null) {
            callback(this);
        }

        destroy();
    }

    function toFront() {
        local index = Ui.windows.find(this);
        if (index == null || index == Ui.windows.len() - 1) {
            return;
        }

        Ui.windows.remove(index);
        Ui.windows.append(this);
        Ui._restack = true;
    }

    function primaryButton(from = null) {
        foreach (child in (from == null ? this : from).children) {
            if (child instanceof UiButton) {
                if (child.primary && child.shown && child.isEnabled()) {
                    return child;
                }

                continue;
            }

            local found = primaryButton(child);
            if (found != null) {
                return found;
            }
        }

        return null;
    }
}
