// Heights of the lines and their places in the panel.
function UiPanel::layout() {
    layoutIn(
        rx + uiPx(padding),
        ry + uiPx(padding),
        rw - 2 * uiPx(padding),
        rh - 2 * uiPx(padding)
    );
}

function UiPanel::layoutIn(x, y, width, height) {
    foreach (child in children) {
        if (!child.visible) {
            child.conceal();
        }
    }

    local all = lines(width);
    local space = gapPx();
    local heights = heightsFor(all, height, space);

    if (scroll != "none" && total(heights, space) > height) {
        local thick = uiPx(UiTheme.scrollbar);
        local inner = width - thick - uiPx(6);
        all = lines(inner);
        heights = heightsFor(all, height, space);
        _limit = lastFirst(heights, height, space);
        first = uiClamp(first, 0, _limit);

        if (strip == null) {
            strip = UiScrollbar(this);
        }

        placeLines(all, heights, x, y, height, space);
        strip.draw(x + width - thick, y, thick, height, all.len(), all.len() - _limit, first);
    } else {
        first = 0;
        _limit = 0;

        if (strip != null) {
            strip.hide();
        }

        placeLines(all, heights, x, y, height, space);
    }

    barShown();
}

function UiPanel::total(heights, space) {
    local out = space * uiMax(0, heights.len() - 1);
    foreach (own in heights) {
        out += own;
    }

    return out;
}

function UiPanel::heightsFor(all, height, space) {
    local heights = [];
    local share = 0.0;

    foreach (line in all) {
        heights.append(lineH(line));
        if (all.len() > 1 || !row) {
            foreach (child in line.items) {
                if (!row) {
                    share += child.flex;
                }
            }
        }
    }

    local free = height - total(heights, space);
    if (all.len() == 1 && row) {
        return [height];
    }

    if (free > 0 && share > 0) {
        foreach (i, line in all) {
            heights[i] += (free * line.items[0].flex / share).tointeger();
        }
    }

    if (free >= 0 || scroll == "always") {
        return heights;
    }

    local slack = [];
    local most = 0;

    foreach (i, line in all) {
        slack.append(uiMax(0, heights[i] - lineLeast(line)));
        most += slack[i];
    }

    if (most > 0) {
        local part = uiMin(1.0, -free / most.tofloat());
        foreach (i, own in slack) {
            heights[i] -= ceil(own * part).tointeger();
        }
    }

    return heights;
}

function UiPanel::lastFirst(heights, room, space) {
    local used = 0;
    for (local i = heights.len() - 1; i >= 0; i--) {
        used += heights[i] + (i < heights.len() - 1 ? space : 0);
        if (used > room) {
            return uiMin(i + 1, heights.len() - 1);
        }
    }

    return 0;
}

function UiPanel::placeLines(all, heights, x, y, height, space) {
    local at = y;
    local full = false;

    foreach (index, line in all) {
        if (index > first && at + heights[index] > y + height && scroll != "none") {
            full = true;
        }

        if (index < first || full) {
            foreach (child in line.items) {
                child.conceal();
            }

            continue;
        }

        local high = uiMin(heights[index], height);
        local left = x;

        foreach (i, child in line.items) {
            local own = !row || (child.fills && child.h == 0)
                ? high
                : uiMin(high, childH(child, line.widths[i]));

            child.place(left, at + (high - own) / 2, line.widths[i], own);
            left += line.widths[i] + space;
        }

        at += heights[index] + space;
    }
}
