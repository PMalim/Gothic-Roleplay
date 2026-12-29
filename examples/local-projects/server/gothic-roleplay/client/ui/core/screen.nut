// Size of the screen, the scale and what the UI remembers on this computer.
UiSizeClasses <- ["small", "medium", "large"];

// On a full HD screen and bigger ones everything is a little larger, so the texts are easy to read.
UiRoomyScale <- 1.15;

function uiScaleFor(width, height, user) {
    local natural = uiMax(1.0, uiMin(width / 1920.0, height / 1080.0));
    return uiClamp(uiMin(natural * user, uiMin(width / 800.0, height / 600.0)), 0.5, 4.0);
}

function uiSizeClassFor(width, height) {
    if (width < 1100 || height < 700) {
        return "small";
    }

    return width < 1800 || height < 1000 ? "medium" : "large";
}

function uiSize(value, available) {
    if (typeof value != "string") {
        return value > 0 ? uiPx(value) : value;
    }

    local mark = value.find("%");
    if (mark == null) {
        throw "UI: a size is a number or a percentage, e.g. \"50%\", not '" + value + "'";
    }

    return (available * value.slice(0, mark).tofloat() / 100.0 + 0.5).tointeger();
}

function Ui::measureScreen() {
    local real = getResolution();
    local w = real.x;
    local h = real.y;
    local shrink = 1.0;

    if (_preview != null) {
        w = _preview.w;
        h = _preview.h;
        shrink = uiMin(1.0, uiMin(real.x / w.tofloat(), real.y / h.tofloat()));
    }

    local natural = uiScaleFor(w, h, userScale);
    local before = sizeClass;
    width = (w * shrink + 0.5).tointeger();
    height = (h * shrink + 0.5).tointeger();
    sizeClass = uiSizeClassFor(w / natural, h / natural);
    scale = natural * shrink * (sizeClass == "large" ? UiRoomyScale : 1.0);
    uiForgetMeasured();

    if (_frame != null) {
        _frame.destroy();
        _frame = null;
    }

    if (_preview != null) {
        _frame = UiPreviewFrame({ text = _preview.w + " x " + _preview.h + "  " + sizeClass });
        _frame.place(0, 0, width, height);
    }

    invalidate(true);
    if (sizeClass != before) {
        uiViewsResized();
    }
}

function Ui::area(safe = false) {
    local w = safe ? uiMin(width, height * 16 / 9) : width;
    return { x = (width - w) / 2, y = 0, w = w, h = height };
}

function Ui::setUserScale(value, save = true) {
    userScale = uiClamp(value.tofloat(), 0.75, 2.0);
    if (save) {
        uiStore("scale", userScale);
    }

    closePopup();
    measureScreen();
}

function Ui::preview(w = null, h = null) {
    _preview = w != null && h != null ? { w = w, h = h } : null;
    closePopup();
    measureScreen();
}

function uiStored(key) {
    return "LocalStorage" in getroottable() ? LocalStorage.getItem("ui." + key) : null;
}

function uiStore(key, value) {
    if ("LocalStorage" in getroottable()) {
        LocalStorage.setItem("ui." + key, value);
    }
}

class UiPreviewFrame extends UiElement {
    text = "";

    function build() {
        for (local i = 0; i < 4; i++) {
            box(UiTheme.texFill);
        }

        glyphs(UiTheme.font);
    }

    function paint() {
        local line = 2;
        _views[0].draw(rx, ry, rw, line, UiTheme.accent);
        _views[1].draw(rx, ry + rh - line, rw, line, UiTheme.accent);
        _views[2].draw(rx, ry, line, rh, UiTheme.accent);
        _views[3].draw(rx + rw - line, ry, line, rh, UiTheme.accent);
        _views[4].draw(rx + uiPx(8), ry + rh - uiPx(26), text, UiTheme.accent);
    }
}
