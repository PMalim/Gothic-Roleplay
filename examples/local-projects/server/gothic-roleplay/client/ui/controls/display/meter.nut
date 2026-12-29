// A thin bar without text.
class UiMeter extends UiElement {
    value = 0.0;
    max = 100.0;
    color = null;

    track = null;
    fill = null;
    border = null;

    function prefW() {
        return uiPx(120);
    }

    function prefH(width) {
        return uiPx(8);
    }

    function build() {
        track = box(UiTheme.texFill);
        fill = box(UiTheme.texFill);
        border = outline();
    }

    function paint() {
        local part = max > 0 ? uiClamp(value / max.tofloat(), 0.0, 1.0) : 0.0;
        track.draw(rx, ry, rw, rh, UiTheme.flatShade);
        fill.draw(rx, ry, (rw * part).tointeger(), rh, color != null ? color : UiTheme.flatFlame);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(1)), UiTheme.flatEdge);
    }
}
