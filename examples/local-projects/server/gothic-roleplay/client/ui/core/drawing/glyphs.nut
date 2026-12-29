// A drawn text.
class UiGlyphs {
    view = null;
    shown = false;
    text = "";
    font = null;
    x = null;
    y = null;
    tint = null;
    scale = 1.0;

    constructor(fontName) {
        font = fontName;
        view = Label(0, 0, "");
        view.font = fontName;
        view.visible = false;
    }

    function draw(nx, ny, value, rgba, zoom = 1.0) {
        if (value == "") {
            hide();
            return;
        }

        if (value != text) {
            view.text = value;
            text = value;
            tint = null;
        }

        local wanted = uiFontScale(font) * zoom;

        if (scale != wanted) {
            scale = wanted;
            view.setScale(scale, scale);
            x = null;
        }

        if (nx != x || ny != y) {
            view.setPositionPx(nx, ny);
            x = nx;
            y = ny;
        }

        if (rgba != tint) {
            view.color.set(rgba[0], rgba[1], rgba[2]);
            view.color.a = rgba[3];
            tint = rgba;
        }

        if (!shown) {
            view.visible = true;
            shown = true;
        }
    }

    function hide() {
        if (shown) {
            view.visible = false;
            shown = false;
        }
    }

    function top() {
        view.top();
    }

    function release() {
        hide();
        view = null;
    }
}
