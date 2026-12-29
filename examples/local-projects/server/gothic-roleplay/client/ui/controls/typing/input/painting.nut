// Draws the text, the selection and the caret.
function UiInput::visibleText() {
    if (!password) {
        return text;
    }

    local mask = "";
    for (local i = 0; i < text.len(); i++) {
        mask += "x";
    }

    return mask;
}

function UiInput::insetPx() {
    return uiPx(10);
}

function UiInput::sidePx() {
    return 0;
}

function UiInput::room() {
    return uiMax(1, rw - 2 * insetPx() - sidePx());
}

function UiInput::widthOf(whole, from, to) {
    return from >= to ? 0 : uiTextWidth(whole.slice(from, to), UiTheme.font);
}

function UiInput::lastFrom(whole) {
    local low = from;
    local high = whole.len();

    while (low < high) {
        local mid = (low + high + 1) / 2;
        if (widthOf(whole, from, mid) <= room()) {
            low = mid;
        } else {
            high = mid - 1;
        }
    }

    return low;
}

function UiInput::paintBack() {
    if (!flat) {
        back.draw(rx, ry, rw, rh, fieldTint());
        return;
    }

    local lit = Ui.focus == this || Ui.hover == this;
    back.draw(rx, ry, rw, rh, UiTheme.flatTile);
    border.draw(
        rx,
        ry,
        rw,
        rh,
        uiMax(1, uiPx(1)),
        lit ? UiTheme.flatLit : UiTheme.flatEdge
    );
}

function UiInput::paint() {
    local whole = visibleText();
    local active = Ui.focus == this;

    if (!active) {
        from = 0;
    }

    from = uiClamp(from, 0, whole.len());
    if (active) {
        if (caret < from) {
            from = caret;
        }

        while (from < caret && widthOf(whole, from, caret) > room()) {
            from++;
        }

        while (from > 0 && widthOf(whole, from - 1, whole.len()) <= room()) {
            from--;
        }
    }

    local x = rx + insetPx();
    local y = ry + (rh - uiPx(18)) / 2;
    local end = lastFrom(whole);
    paintBack();

    if (whole == "" && !active) {
        label.draw(x, y, uiEllipsis(placeholder, UiTheme.font, room()), UiTheme.muted);
    } else {
        label.draw(x, y, whole.slice(from, end), textTint());
    }

    local markFrom = uiClamp(uiMin(anchor, caret), from, end);
    local markTo = uiClamp(uiMax(anchor, caret), from, end);

    if (active && markFrom < markTo) {
        mark.draw(
            x + widthOf(whole, from, markFrom),
            y,
            widthOf(whole, markFrom, markTo),
            uiPx(18),
            UiTheme.select
        );
    } else {
        mark.hide();
    }

    if (active && _blinkOn) {
        bar.draw(
            x + widthOf(whole, from, caret),
            y,
            uiMax(1, uiPx(2)),
            uiPx(18),
            UiTheme.title
        );
    } else {
        bar.hide();
    }
}

function UiInput::blink(now) {
    if (now >= _blinkAt) {
        _blinkOn = !_blinkOn;
        _blinkAt = now + 500;
        repaint();
    }
}

function UiInput::awake() {
    _blinkOn = true;
    _blinkAt = getTickCount() + 500;
}
