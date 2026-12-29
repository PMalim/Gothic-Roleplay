// Four thin lines around a rectangle.
class UiOutline {
    parts = null;
    shown = false;

    constructor() {
        parts = [];
        for (local i = 0; i < 4; i++) {
            parts.append(UiBox(UiTheme.texFill));
        }
    }

    function draw(x, y, w, h, thick, rgba) {
        parts[0].draw(x, y, w, thick, rgba);
        parts[1].draw(x, y + h - thick, w, thick, rgba);
        parts[2].draw(x, y + thick, thick, h - 2 * thick, rgba);
        parts[3].draw(x + w - thick, y + thick, thick, h - 2 * thick, rgba);
        shown = true;
    }

    function hide() {
        if (shown) {
            foreach (part in parts) {
                part.hide();
            }

            shown = false;
        }
    }

    function top() {
        foreach (part in parts) {
            part.top();
        }
    }

    function release() {
        foreach (part in parts) {
            part.release();
        }

        parts.clear();
        shown = false;
    }
}
