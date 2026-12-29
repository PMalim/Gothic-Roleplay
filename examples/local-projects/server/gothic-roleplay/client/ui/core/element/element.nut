// The base of everything visible: place, children and options.
class UiElement {
    w = 0;
    h = 0;
    responsive = null;
    flex = 0;
    visible = true;
    enabled = true;
    tooltip = "";
    tag = null;

    fills = false;
    parent = null;
    children = null;
    rx = 0;
    ry = 0;
    rw = 0;
    rh = 0;
    shown = false;
    destroyed = false;
    interactive = false;
    focusable = false;
    wantsText = false;
    wantsKeys = false;
    keepsFocus = false;
    _views = null;
    _built = false;
    _class = "";
    _base = null;

    constructor(options = null) {
        children = [];
        _views = [];

        if (options != null) {
            apply(options);
        }
    }

    function isEnabled() {
        for (local element = this; element != null; element = element.parent) {
            if (!element.enabled) {
                return false;
            }
        }

        return true;
    }

    function contains(px, py) {
        return shown && px >= rx && py >= ry && px < rx + rw && py < ry + rh;
    }

    function hit(px, py) {
        if (!contains(px, py)) {
            return null;
        }

        for (local i = children.len() - 1; i >= 0; i--) {
            local found = children[i].hit(px, py);
            if (found != null) {
                return found;
            }
        }

        return interactive || tooltip != "" ? this : null;
    }

    function prefW() {
        return uiPx(100);
    }

    function prefH(width) {
        return uiPx(UiTheme.rowHeight);
    }

    function leastH(width) {
        return prefH(width);
    }

    function focusChildren() {
        return children;
    }

    function build() {}

    function layout() {}

    function paint() {}

    function pressed(px, py) {}

    function dragged(px, py) {}

    function released(px, py, inside) {}

    function hovered(px, py) {}

    function wheel(direction) {
        return false;
    }

    function key(code) {
        return false;
    }

    function escape() {
        return false;
    }

    function character(code) {}

    function paste(text) {}

    function focused(on) {
        repaint();
    }
}
