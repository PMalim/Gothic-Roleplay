// A bar of progress with a text.
class UiProgress extends UiElement {
    value = 0.0;
    max = 100.0;
    text = "";
    file = null;
    back = null;
    fill = null;
    label = null;

    function prefW() {
        return uiPx(200);
    }

    function prefH(width) {
        return uiPx(22);
    }

    function build() {
        back = box(UiTheme.texBarBack);
        fill = box(file != null ? file : UiTheme.texBar);
        label = glyphs(UiTheme.font);
    }

    function paint() {
        local part = max > 0 ? uiClamp(value / max.tofloat(), 0.0, 1.0) : 0.0;
        if (file != null) {
            fill.texture(file);
        }

        back.draw(rx, ry, rw, rh, UiTheme.plain);
        local dx = rw * 7 / 256;
        local dy = rh * 6 / 32;

        fill.draw(
            rx + dx,
            ry + dy,
            ((rw - 2 * dx) * part).tointeger(),
            rh - 2 * dy,
            UiTheme.plain
        );

        label.draw(
            rx + (rw - uiTextWidth(text, UiTheme.font)) / 2,
            ry + (rh - uiPx(18)) / 2,
            text,
            UiTheme.text
        );
    }

    function setValue(level) {
        value = level;
        repaint();
    }
}
