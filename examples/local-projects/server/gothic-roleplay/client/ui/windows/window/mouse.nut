// Moving, resizing and closing a window with the mouse.
function UiWindow::zone(px, py) {
    local head = titlePx();
    if (resizable && px >= rx + rw - uiPx(20) && py >= ry + rh - uiPx(17)) {
        return "size";
    }

    if (py >= ry + head) {
        return "";
    }

    if (closable && px >= rx + rw - head) {
        return "close";
    }

    return movable ? "move" : "";
}

function UiWindow::barShown() {}

function UiWindow::hit(px, py) {
    local found = base.hit(px, py);
    return found == null && contains(px, py) ? this : found;
}

function UiWindow::hovered(px, py) {
    repaint();
}

function UiWindow::pressed(px, py) {
    if (scrolling() && strip.contains(px, py)) {
        _mode = "bar";
        base.pressed(px, py);
        return;
    }

    _mode = zone(px, py);
    _dx = _mode == "size" ? rx + rw - px : px - rx;
    _dy = _mode == "size" ? ry + rh - py : py - ry;
}

function UiWindow::dragged(px, py) {
    if (_mode == "bar") {
        base.dragged(px, py);
    } else if (_mode == "move") {
        keep(px - _dx, py - _dy, rw, rh);
    } else if (_mode == "size") {
        local area = Ui.area(safe);
        local width = uiClamp(px + _dx - rx, uiPx(minW), area.x + area.w - rx);
        local height = uiClamp(py + _dy - ry, uiPx(minH), area.h - ry);
        w = width / Ui.scale;
        h = height / Ui.scale;
        keep(rx, ry, width, height);
    }
}

function UiWindow::released(px, py, inside) {
    local closing = _mode == "close" && inside && zone(px, py) == "close";
    if (_mode == "move" || _mode == "size") {
        remember();
    }

    base.released(px, py, inside);
    _mode = "";

    if (closing) {
        close();
    }
}
