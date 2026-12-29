// Draws the rows, the columns and the bar.
function UiList::cellText(item, column) {
    if (typeof item == "array") {
        return column < item.len() ? item[column].tostring() : "";
    }

    if (column > 0) {
        return "";
    }

    return uiItemText(item);
}

function UiList::columnWidths(width) {
    if (columns == null) {
        return [width];
    }

    local out = [];
    local free = width;
    local open = 0;

    foreach (info in columns) {
        local cw = "from" in info && width < uiPx(info.from)
            ? -1
            : ("w" in info ? uiSize(info.w, width) : 0);

        out.append(cw);

        if (cw > 0) {
            free -= cw;
        }

        if (cw == 0) {
            open++;
        }
    }

    foreach (i, cw in out) {
        out[i] = cw == 0 ? uiMax(0, free / open) : uiMax(0, cw);
    }

    return out;
}

function UiList::paint() {
    local visibleRows = page();
    local inset = insetPx();
    local step = rowPx();
    local top = ry + inset + headPx();
    first = uiClamp(first, 0, uiMax(0, items.len() - visibleRows));
    back.draw(rx, ry, rw, rh, Ui.focus == this ? UiTheme.fieldHover : UiTheme.window);
    local scrolls = items.len() > visibleRows;
    local barW = uiPx(UiTheme.scrollbar);
    local inner = rw - 2 * inset - (scrolls ? barW + uiPx(4) : 0);
    local widths = columnWidths(inner - uiPx(8));

    while (heads.len() < (columns != null ? columns.len() : 0)) {
        heads.append(glyphs(UiTheme.font));
    }

    while (cells.len() < visibleRows * widths.len()) {
        cells.append(glyphs(UiTheme.font));
    }

    local x = rx + inset + uiPx(5);
    if (columns != null) {
        foreach (index, column in columns) {
            heads[index].draw(
                x,
                ry + inset + uiPx(1),
                uiEllipsis(column.title, UiTheme.font, widths[index] - uiPx(6)),
                UiTheme.title
            );

            x += widths[index];
        }
    }

    local used = 0;
    for (local row = 0; row < visibleRows && first + row < items.len(); row++) {
        x = rx + inset + uiPx(5) + indentPx(first + row);
        foreach (index, width in widths) {
            cells[used++].draw(
                x,
                top + row * step + uiPx(1),
                uiEllipsis(
                    cellText(items[first + row], index),
                    UiTheme.font,
                    width - uiPx(6) - (index == 0 ? indentPx(first + row) : 0)
                ),
                textTint(first + row == selected ? UiTheme.title : null)
            );

            x += width;
        }
    }

    for (; used < cells.len(); used++) {
        cells[used].hide();
    }

    if (selected >= first && selected < uiMin(items.len(), first + visibleRows)) {
        mark.draw(rx + inset, top + (selected - first) * step, inner, step, UiTheme.select);
    } else {
        mark.hide();
    }

    if (over >= first && over < uiMin(items.len(), first + visibleRows) && Ui.hover == this) {
        glow.draw(rx + inset, top + (over - first) * step, inner, step, UiTheme.hover);
    } else {
        glow.hide();
    }

    bar.draw(
        rx + rw - inset - barW,
        top,
        barW,
        visibleRows * step,
        items.len(),
        visibleRows,
        first
    );
}

function UiList::indentPx(index) {
    return 0;
}
