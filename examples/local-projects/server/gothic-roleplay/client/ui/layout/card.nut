// The ground of every window: one even dark surface in a gold frame.
class UiCard extends UiPanel {
    fill = null;
    border = null;

    constructor(options = null) {
        padding = 16;
        base.constructor(options);
    }

    function build() {
        fill = box(UiTheme.texPanel);
        border = gilt();
    }

    function paint() {
        fill.draw(rx, ry, rw, rh, UiTheme.flatPanel);
        border.draw(rx, ry, rw, rh);
    }
}
