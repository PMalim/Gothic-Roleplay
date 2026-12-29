// Selecting and scrolling with the mouse.
function UiLog::pressed(px, py) {
    if (scrollbar.contains(px, py) && scrollbar.grab(px, py)) {
        scrollTo(scrollbar.at(py));
        return;
    }

    if (onSelect != null) {
        local handler = onSelect;
        handler(this);
    }

    local point = pointAt(px, py);
    if (point == null) {
        return;
    }

    local now = getTickCount();
    local again = now - _clickAt < 350
        && _clicked != null
        && _clicked.id == point.id
        && abs(_clicked.at - point.at) <= 1;

    _clicks = again ? _clicks + 1 : 1;
    _clickAt = now;
    _clicked = point;

    if (_clicks == 2) {
        selectWord(point);
    } else if (_clicks == 3) {
        select({ id = point.id, at = 0 }, { id = point.id, at = entryOf(point.id).text.len() });
    } else {
        select(Ui.shift() && start != null ? start : point, point);
    }
}

function UiLog::dragged(px, py) {
    if (scrollbar._grab >= 0) {
        scrollTo(scrollbar.at(py));
        return;
    }

    local point = _clicks > 1 ? null : pointAt(px, py);
    if (point != null && start != null) {
        select(start, point);
    }
}

function UiLog::released(px, py, inside) {
    scrollbar._grab = -1;
    repaint();
}

function UiLog::holdEdge(now) {
    if (Ui.grabbed != this || scrollbar._grab >= 0 || now < _holdAt) {
        return;
    }

    local above = Ui.mouseY < ry;
    if (!above && Ui.mouseY < ry + rh) {
        return;
    }

    _holdAt = now + 60;
    scrollBy(above ? -1 : 1);
    dragged(Ui.mouseX, Ui.mouseY);
}

function UiLog::wheel(direction) {
    if (lastTop() == 0) {
        return false;
    }

    scrollBy(direction > 0 ? -3 : 3);
    return true;
}
