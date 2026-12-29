// The mouse in a field with many lines.
function UiTextArea::charAtPoint(px, py) {
    local all = segments();
    local offset = py - ry - uiPx(7);
    local index = uiClamp(top + (offset < 0 ? -1 : offset / linePx()), 0, all.len() - 1);
    local segment = all[index];
    return nearest(segment, px - rx - insetPx());
}

function UiTextArea::nearest(segment, wanted) {
    for (local i = segment.from; i < segment.to; i++) {
        if (
            wanted
            < (widthOf(text, segment.from, i) + widthOf(text, segment.from, i + 1)) / 2
        ) {
            return i;
        }
    }

    return segment.to < text.len() && text[segment.to] != '\n' && segment.to > segment.from
        ? segment.to - 1
        : segment.to;
}

function UiTextArea::pressed(px, py) {
    if (scrollbar.contains(px, py) && scrollbar.grab(px, py)) {
        scrollTo(scrollbar.at(py));
        return;
    }

    moveTo(charAtPoint(px, py), Ui.shift());
}

function UiTextArea::dragged(px, py) {
    if (scrollbar._grab >= 0) {
        scrollTo(scrollbar.at(py));
    } else {
        moveTo(charAtPoint(px, py), true);
    }
}

function UiTextArea::released(px, py, inside) {
    scrollbar._grab = -1;
    repaint();
}

function UiTextArea::wheel(direction) {
    if (segments().len() <= page()) {
        return false;
    }

    scrollTo(top + (direction > 0 ? -2 : 2));
    return true;
}
