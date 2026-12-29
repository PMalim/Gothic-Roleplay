// A filled rectangle with an outline.
class UiFrame {
    parts = null;
    shade = null;
    shown = false;

    constructor(texture, tint) {
        shade = tint;
        parts = [UiBox(texture), UiOutline()];
    }

    function draw(x, y, w, h, rgba) {
        parts[0].draw(x, y, w, h, shade);
        parts[1].draw(x, y, w, h, uiMax(1, uiPx(1)), rgba);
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
