// Scrolling a panel that has no room for all children.
function UiPanel::barShown() {
    interactive = scrolling();
}

function UiPanel::scrolling() {
    return strip != null && strip.thumb.shown;
}

function UiPanel::hit(px, py) {
    if (scrolling() && strip.contains(px, py)) {
        return this;
    }

    local found = base.hit(px, py);
    return found == this && tooltip == "" ? null : found;
}

function UiPanel::scrollTo(line) {
    line = uiClamp(line, 0, _limit);
    if (line != first) {
        first = line;
        Ui.invalidate();
    }
}

function UiPanel::pressed(px, py) {
    if (scrolling() && strip.grab(px, py)) {
        scrollTo(strip.at(py));
    }
}

function UiPanel::dragged(px, py) {
    if (strip != null && strip._grab >= 0) {
        scrollTo(strip.at(py));
    }
}

function UiPanel::released(px, py, inside) {
    if (strip != null) {
        strip._grab = -1;
        Ui.invalidate();
    }
}

function UiPanel::wheel(direction) {
    if (!scrolling()) {
        return false;
    }

    scrollTo(first + (direction > 0 ? -1 : 1));
    return true;
}

function UiPanel::reveal(child) {
    if (child.shown || !scrolling()) {
        return;
    }

    local before = first;
    first = 0;
    layout();

    while (!child.shown && first < _limit) {
        first++;
        layout();
    }

    if (!child.shown) {
        first = before;
    }

    Ui.invalidate(true);
}
