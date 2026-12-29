// Draws the lines, the selection and the caret.
function UiTextArea::paint() {
    local all = segments();
    local visibleRows = page();
    local active = Ui.focus == this;
    local x = rx + insetPx();
    local y = ry + uiPx(7);
    local step = linePx();
    top = uiClamp(top, 0, uiMax(0, all.len() - visibleRows));
    back.draw(rx, ry, rw, rh, active ? UiTheme.fieldHover : UiTheme.window);

    while (labels.len() < visibleRows) {
        marks.append(box(UiTheme.texFill));
        labels.append(glyphs(UiTheme.font));
    }

    local first = uiMin(anchor, caret);
    local last = uiMax(anchor, caret);

    foreach (i, label in labels) {
        local index = top + i;
        if (i >= visibleRows || index >= all.len()) {
            label.hide();
            marks[i].hide();
            continue;
        }

        local segment = all[index];
        local markFrom = uiClamp(first, segment.from, segment.to);
        local markTo = uiClamp(last, segment.from, segment.to);
        label.draw(x, y + i * step, text.slice(segment.from, segment.to), textTint());

        if (active && markFrom < markTo) {
            marks[i].draw(
                x + widthOf(text, segment.from, markFrom),
                y + i * step,
                widthOf(text, markFrom, markTo),
                step,
                UiTheme.select
            );
        } else {
            marks[i].hide();
        }
    }

    if (text == "" && !active) {
        labels[0].draw(x, y, uiEllipsis(placeholder, UiTheme.font, room()), UiTheme.muted);
    }

    local row = rowOf(caret);
    if (active && _blinkOn && row >= top && row < top + visibleRows) {
        bar.draw(
            x + widthOf(text, all[row].from, caret),
            y + (row - top) * step,
            uiMax(1, uiPx(2)),
            uiPx(18),
            UiTheme.title
        );
    } else {
        bar.hide();
    }

    scrollbar.draw(
        rx + rw - uiPx(UiTheme.scrollbar + 5),
        y,
        uiPx(UiTheme.scrollbar),
        visibleRows * step,
        all.len(),
        visibleRows,
        top
    );
}
