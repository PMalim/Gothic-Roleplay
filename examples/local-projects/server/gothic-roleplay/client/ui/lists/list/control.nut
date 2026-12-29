// The mouse and the keys of a list.
function UiList::rowAt(px, py) {
    local y = py - ry - insetPx() - headPx();
    if (y < 0 || px < rx || px >= rx + rw) {
        return -1;
    }

    local index = first + y / rowPx();
    return index < items.len() && index < first + page() ? index : -1;
}

function UiList::hovered(px, py) {
    local row = rowAt(px, py);
    if (row != over) {
        over = row;
        repaint();
    }
}

function UiList::pressed(px, py) {
    if (bar.grab(px, py)) {
        scrollTo(bar.at(py));
        return;
    }

    local row = rowAt(px, py);
    local now = getTickCount();

    if (row < 0) {
        return;
    }

    local twice = row == _clickRow && now - _clickAt < 350;
    _clickRow = twice ? -1 : row;
    _clickAt = now;
    select(row);

    if (twice && !destroyed) {
        activate();
    }
}

function UiList::dragged(px, py) {
    if (bar._grab >= 0) {
        scrollTo(bar.at(py));
    }
}

function UiList::released(px, py, inside) {
    bar._grab = -1;
}

function UiList::wheel(direction) {
    if (items.len() <= page()) {
        return false;
    }

    scrollTo(first + (direction > 0 ? -3 : 3));
    hovered(Ui.mouseX, Ui.mouseY);
    return true;
}

function UiList::key(code) {
    if (code == KEY_UP) {
        select(selected - 1);
    } else if (code == KEY_DOWN) {
        select(selected + 1);
    } else if (code == KEY_PRIOR) {
        select(selected - page());
    } else if (code == KEY_NEXT) {
        select(selected + page());
    } else if (code == KEY_HOME) {
        select(0);
    } else if (code == KEY_END) {
        select(items.len() - 1);
    } else if (code == KEY_RETURN || code == KEY_NUMPADENTER) {
        activate();
    } else {
        return false;
    }

    return true;
}
