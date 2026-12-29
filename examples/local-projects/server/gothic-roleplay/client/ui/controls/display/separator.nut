// A thin line between parts of a window.
class UiSeparator extends UiElement {
    line = null;

    function prefH(width) {
        return uiPx(5);
    }

    function build() {
        line = box(UiTheme.texFill);
    }

    function paint() {
        line.draw(rx, ry + rh / 2, rw, uiMax(1, uiPx(1)), UiTheme.line);
    }
}
