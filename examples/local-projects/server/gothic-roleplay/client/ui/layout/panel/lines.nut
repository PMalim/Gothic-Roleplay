// Which children stand in one line, and how wide they are.
function UiPanel::live() {
    foreach (child in children) {
        child.adapt();
    }

    return children.filter(@(i, child) child.visible);
}

function UiPanel::childH(child, width) {
    local own = uiSize(child.h, rh);
    return own > 0 ? own : child.prefH(width);
}

function UiPanel::rowWidths(items, inner) {
    local widths = [];
    local room = uiMax(1, inner - gapPx() * uiMax(0, items.len() - 1));
    local used = 0;
    local share = 0.0;

    foreach (child in items) {
        local width = uiSize(child.w, inner);
        if (width < 0) {
            width = child.prefW();
        }

        if (width == 0) {
            share += child.flex > 0 ? child.flex : 1;
        }

        widths.append(width);
        used += width;
    }

    if (used > room) {
        foreach (i, width in widths) {
            widths[i] = width * room / used;
        }
    }

    local free = uiMax(0, room - used);
    foreach (i, child in items) {
        if (widths[i] == 0) {
            widths[i] = share > 0
                ? (free * (child.flex > 0 ? child.flex : 1) / share).tointeger()
                : 0;
        }
    }

    return widths;
}

function UiPanel::lines(width) {
    local items = live();
    local out = [];

    if (!row || (stackBelow > 0 && width < uiPx(stackBelow))) {
        foreach (child in items) {
            local own = row ? 0 : uiSize(child.w, width);

            out.append({
                items = [child],
                widths = [
                    own > 0
                        ? uiMin(own, width)
                        : (own < 0 ? uiMin(child.prefW(), width) : width),
                ],
            });
        }

        return out;
    }

    if (!wrap) {
        if (items.len() > 0) {
            out.append({ items = items, widths = rowWidths(items, width) });
        }

        return out;
    }

    local line = [];
    local used = 0;
    local space = gapPx();

    foreach (child in items) {
        local own = uiSize(child.w, width);
        if (own <= 0) {
            own = child.prefW();
        }

        if (line.len() > 0 && used + space + own > width) {
            out.append({ items = line, widths = rowWidths(line, width) });
            line = [];
            used = 0;
        }

        used += own + (line.len() > 0 ? space : 0);
        line.append(child);
    }

    if (line.len() > 0) {
        out.append({ items = line, widths = rowWidths(line, width) });
    }

    return out;
}

function UiPanel::lineH(line) {
    local out = 0;
    foreach (i, child in line.items) {
        out = uiMax(out, childH(child, line.widths[i]));
    }

    return out;
}

function UiPanel::lineLeast(line) {
    local out = 0;
    foreach (i, child in line.items) {
        local own = uiSize(child.h, rh);
        out = uiMax(out, own > 0 ? own : child.leastH(line.widths[i]));
    }

    return out;
}
