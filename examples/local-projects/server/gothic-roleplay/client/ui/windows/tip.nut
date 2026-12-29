// A hint next to the mouse.
class UiTip extends UiElement {
    text = "";
    back = null;
    lines = null;

    function build() {
        back = frame();
        foreach (line in lines) {
            glyphs(UiTheme.font);
        }
    }

    function open(px, py) {
        lines = uiWrap(text, UiTheme.font, uiPx(320));
        local width = 0;

        foreach (line in lines) {
            width = uiMax(width, uiTextWidth(line, UiTheme.font));
        }

        width += uiPx(20);
        local height = lines.len() * uiPx(UiTheme.lineHeight) + uiPx(12);
        local y = py + uiPx(24);

        if (y + height > Ui.height) {
            y = py - height - uiPx(6);
        }

        place(uiClamp(px + uiPx(10), 0, uiMax(0, Ui.width - width)), uiMax(0, y), width, height);
    }

    function paint() {
        back.draw(rx, ry, rw, rh, UiTheme.line);
        foreach (i, line in lines) {
            _views[i + 1].draw(
                rx + uiPx(10),
                ry + uiPx(6) + i * uiPx(UiTheme.lineHeight),
                line,
                UiTheme.text
            );
        }
    }
}
