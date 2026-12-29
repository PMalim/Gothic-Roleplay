// The caret, the selection and the mouse.
function UiInput::selection() {
    return text.slice(uiMin(anchor, caret), uiMax(anchor, caret));
}

function UiInput::moveTo(position, extend) {
    caret = uiClamp(position, 0, text.len());
    if (!extend) {
        anchor = caret;
    }

    awake();
    repaint();
}

function UiInput::wordFrom(position, step) {
    local spaces = @(i) text[i] == ' ';
    if (step < 0) {
        while (position > 0 && spaces(position - 1)) {
            position--;
        }

        while (position > 0 && !spaces(position - 1)) {
            position--;
        }
    } else {
        while (position < text.len() && !spaces(position)) {
            position++;
        }

        while (position < text.len() && spaces(position)) {
            position++;
        }
    }

    return position;
}

function UiInput::charAt(px) {
    local whole = visibleText();
    local end = lastFrom(whole);
    local x = rx + insetPx();

    for (local i = from; i < end; i++) {
        if (px < x + (widthOf(whole, from, i) + widthOf(whole, from, i + 1)) / 2) {
            return i;
        }
    }

    return end;
}

function UiInput::focused(on) {
    if (on) {
        anchor = 0;
        caret = text.len();
        awake();
    } else {
        anchor = caret;
    }

    repaint();
}

function UiInput::pressed(px, py) {
    local now = getTickCount();
    if (now - _clickAt < 350) {
        anchor = 0;
        caret = text.len();
        awake();
        return;
    }

    _clickAt = now;
    moveTo(charAt(px), Ui.shift());
}

function UiInput::dragged(px, py) {
    if (px >= rx + rw - insetPx() - sidePx()) {
        moveTo(caret + 1, true);
    } else if (px < rx + insetPx()) {
        moveTo(caret - 1, true);
    } else {
        moveTo(charAt(px), true);
    }
}
