// A line between parts of a window, with an optional sign in the middle.
class UiOrnament extends UiElement {
    mark = "";
    markSize = 12;
    lineLeft = null;
    lineRight = null;
    center = null;

    function prefH(width) {
        return uiPx(mark != "" ? uiMax(16, markSize) : 12);
    }

    function build() {
        lineLeft = box(UiTheme.texFill);
        lineRight = box(UiTheme.texFill);

        if (mark != "") {
            center = box(mark);
        }
    }

    function paint() {
        local size = uiPx(markSize);
        local thick = uiMax(1, uiPx(1));
        local y = ry + rh / 2;
        local half = rw / 2;
        local space = mark != "" ? size / 2 + uiPx(8) : 0;

        lineLeft.draw(rx, y, half - space, thick, UiTheme.flatEdge);
        lineRight.draw(rx + half + space, y, rw - half - space, thick, UiTheme.flatEdge);

        if (center != null) {
            center.draw(rx + half - size / 2, y - size / 2, size, size, UiTheme.flatIcon);
        }
    }
}
