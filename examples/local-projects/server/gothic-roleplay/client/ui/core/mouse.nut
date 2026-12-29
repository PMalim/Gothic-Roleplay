// Clicks, dragging and the wheel.
function Ui::pick(px, py) {
    if (popup != null) {
        return popup.content.hit(px, py);
    }

    for (local i = windows.len() - 1; i >= 0; i--) {
        local window = windows[i];
        if (window.capture) {
            local found = window.hit(px, py);
            if (found != null) {
                return found;
            }
        }

        if (window.modal) {
            return null;
        }
    }

    return null;
}

function Ui::mouseDown() {
    if (!capturing || grabbed != null) {
        return;
    }

    moveMouse();
    if (popup != null) {
        local inside = popup.content.contains(mouseX, mouseY);
        if (!inside) {
            closePopup();
            return;
        }
    }

    local target = pick(mouseX, mouseY);
    dismissTip();

    if (target == null) {
        setFocus(null);
        return;
    }

    if (popup == null) {
        target.root().toFront();
        if (!target.interactive) {
            target = target.root();
        }

        if (!target.isEnabled()) {
            return;
        }

        if (!target.keepsFocus) {
            setFocus(target.focusable ? target : null);
        }
    }

    grabbed = target.weakref();
    target.pressed(mouseX, mouseY);

    if (!target.destroyed) {
        target.repaint();
    }
}

function Ui::mouseUp() {
    if (grabbed == null) {
        return;
    }

    moveMouse();
    if (grabbed == null) {
        return;
    }

    local target = grabbed;
    grabbed = null;

    if (target.destroyed) {
        return;
    }

    target.released(mouseX, mouseY, target.contains(mouseX, mouseY));
    if (!target.destroyed) {
        target.repaint();
    }
}

function Ui::moveMouse() {
    local at = getCursorPositionPx();
    if (at.x == mouseX && at.y == mouseY) {
        return;
    }

    mouseX = at.x;
    mouseY = at.y;

    if (grabbed != null) {
        grabbed.dragged(mouseX, mouseY);
        return;
    }

    setHover(pick(mouseX, mouseY));
    if (hover != null) {
        hover.hovered(mouseX, mouseY);
    }
}

function Ui::mouseWheel(direction) {
    if (!capturing || chatInputIsOpen()) {
        return;
    }

    dismissTip();
    if (popup != null) {
        popup.content.wheel(direction);
        return;
    }

    for (local element = pick(mouseX, mouseY); element != null; element = element.parent) {
        if (element.wheel(direction)) {
            return;
        }
    }

    local window = activeWindow();
    if (window != null) {
        wheelInside(window, direction);
    }
}

function Ui::wheelInside(element, direction) {
    if (!element.contains(mouseX, mouseY)) {
        return false;
    }

    foreach (child in element.children) {
        if (wheelInside(child, direction)) {
            return true;
        }
    }

    return element.wheel(direction);
}
