// Where a window stands and how big it is. Its place is remembered.
function UiWindow::titlePx() {
    return title != "" || (closable && movable) ? uiPx(UiTheme.titleHeight) : 0;
}

function UiWindow::arrange() {
    adapt();
    local area = Ui.area(safe);
    local width = uiSize(w, area.w);

    if (width <= 0) {
        width = prefW();
    }

    width = uiMin(uiMax(width, uiPx(minW)), area.w);
    local height = uiSize(h, area.h);

    if (height <= 0) {
        height = titlePx() + prefH(width);
    }

    height = uiMin(height, area.h);

    local left = _fx != null
        ? _fx * (area.w - width)
        : along(x, anchor.find("left"), anchor.find("right"), area.w - width);

    local top = _fy != null
        ? _fy * (area.h - height)
        : along(y, anchor.find("top"), anchor.find("bottom"), area.h - height);

    place(
        area.x + uiClamp((left + 0.5).tointeger(), 0, area.w - width),
        area.y + uiClamp((top + 0.5).tointeger(), 0, area.h - height),
        width,
        height
    );
}

function UiWindow::along(offset, low, high, room) {
    local by = offset != null ? uiPx(offset) : 0;
    if (high != null) {
        return room - by;
    }

    return low != null || (anchor == "" && offset != null) ? by : room / 2 + by;
}

function UiWindow::keep(left, top, width, height) {
    local area = Ui.area(safe);
    local roomX = area.w - width;
    local roomY = area.h - height;
    _fx = roomX > 0 ? uiClamp((left - area.x) / roomX.tofloat(), 0.0, 1.0) : 0.0;
    _fy = roomY > 0 ? uiClamp((top - area.y) / roomY.tofloat(), 0.0, 1.0) : 0.0;
    Ui.invalidate();
}

function UiWindow::remember() {
    if (id == "" || Ui._preview != null) {
        return;
    }

    local place = { x = _fx, y = _fy };
    if (resizable) {
        place.w <- w;
        place.h <- h;
    }

    uiStore("window." + id, place);
}

function UiWindow::restore() {
    local saved = id != "" && movable ? uiStored("window." + id) : null;
    if (typeof saved != "table" || !("x" in saved) || saved.x == null) {
        return;
    }

    _fx = saved.x;
    _fy = saved.y;

    if (resizable && "w" in saved) {
        w = saved.w;
        h = saved.h;
    }
}

function UiWindow::layout() {
    local pad = uiPx(padding);
    local head = titlePx();
    layoutIn(rx + pad, ry + head + pad, rw - 2 * pad, rh - head - 2 * pad);
}
