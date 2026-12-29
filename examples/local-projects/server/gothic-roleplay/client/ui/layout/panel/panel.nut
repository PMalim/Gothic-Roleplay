// Children one under another or in a row, scrolled when there is no room.
class UiPanel extends UiElement {
    padding = 0;
    gap = null;
    fills = true;
    row = false;
    wrap = false;
    stackBelow = 0;
    scroll = "auto";

    first = 0;
    strip = null;
    _limit = 0;

    function gapPx() {
        return uiPx(gap != null ? gap : UiTheme.gap);
    }

    function prefW() {
        local total = 0;
        local items = live();

        foreach (child in items) {
            local width = typeof child.w != "string" && child.w > 0 ? uiPx(child.w) : child.prefW();
            total = row ? total + width : uiMax(total, width);
        }

        return total + (row ? gapPx() * uiMax(0, items.len() - 1) : 0) + 2 * uiPx(padding);
    }

    function prefH(width) {
        local all = lines(width - 2 * uiPx(padding));
        local total = gapPx() * uiMax(0, all.len() - 1);

        foreach (line in all) {
            total += lineH(line);
        }

        return total + 2 * uiPx(padding);
    }

    function leastH(width) {
        if (!row) {
            return scroll == "none"
                ? prefH(width)
                : uiMin(prefH(width), uiPx(90) + 2 * uiPx(padding));
        }

        local all = lines(width - 2 * uiPx(padding));
        local total = gapPx() * uiMax(0, all.len() - 1);

        foreach (line in all) {
            total += lineLeast(line);
        }

        return total + 2 * uiPx(padding);
    }
}
