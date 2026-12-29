// Children in columns.
class UiGrid extends UiPanel {
    columns = 3;
    minColumn = 0;

    constructor(options = null) {
        row = true;
        base.constructor(options);
    }

    function columnsFor(width) {
        if (minColumn <= 0) {
            return uiMax(1, columns);
        }

        return uiClamp((width + gapPx()) / (uiPx(minColumn) + gapPx()), 1, uiMax(1, columns));
    }

    function lines(width) {
        local items = live();
        local count = columnsFor(width);
        local own = (width - gapPx() * (count - 1)) / count;
        local out = [];

        foreach (i, child in items) {
            if (i % count == 0) {
                out.append({ items = [], widths = [] });
            }

            local fixed = uiSize(child.w, own);
            out.top().items.append(child);
            out.top().widths.append(fixed > 0 ? uiMin(fixed, own) : own);
        }

        return out;
    }

    function prefW() {
        local widest = uiPx(minColumn);
        foreach (child in live()) {
            widest = uiMax(widest, child.prefW());
        }

        return widest * columns + gapPx() * (columns - 1) + 2 * uiPx(padding);
    }

    function leastH(width) {
        local all = lines(width - 2 * uiPx(padding));

        return all.len() < 2
            ? prefH(width)
            : uiMin(prefH(width), 2 * lineH(all[0]) + gapPx() + 2 * uiPx(padding));
    }

    function placeLines(all, heights, x, y, height, space) {
        base.placeLines(all, heights, x, y, height, space);
        if (all.len() == 0) {
            return;
        }

        local width = rw - 2 * uiPx(padding) - (_limit > 0 ? uiPx(UiTheme.scrollbar + 6) : 0);
        local count = columnsFor(width);
        local own = (width - space * (count - 1)) / count;

        foreach (line in all) {
            foreach (i, child in line.items) {
                if (child.shown && child.rw < own) {
                    child.place(x + i * (own + space), child.ry, child.rw, child.rh);
                }
            }
        }
    }
}
