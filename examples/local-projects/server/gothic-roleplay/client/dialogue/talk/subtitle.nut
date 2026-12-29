// Who speaks and what they say.
class DialogueSubtitle extends DialogueBox {
    speaker = "";
    text = "";
    name = null;
    rows = null;

    function build() {
        base.build();
        name = glyphs(UiTheme.font);
        rows = [];
    }

    function wrapped(width) {
        return uiWrap(text, UiTheme.font, width - uiPx(40));
    }

    function prefH(width) {
        return uiPx(24) + (wrapped(width).len() + 1) * uiPx(UiTheme.lineHeight);
    }

    function paint() {
        paintBox();
        local lines = wrapped(rw);
        local step = uiPx(UiTheme.lineHeight);
        drawCentered(name, speaker, ry + uiPx(12), DialogueColors.speaker);

        while (rows.len() < lines.len()) {
            rows.append(glyphs(UiTheme.font));
        }

        foreach (i, row in rows) {
            if (i < lines.len()) {
                drawCentered(row, lines[i], ry + uiPx(12) + (i + 1) * step, DialogueColors.line);
            } else {
                row.hide();
            }
        }
    }

    function drawCentered(view, value, y, color) {
        view.draw(rx + (rw - uiTextWidth(value, UiTheme.font)) / 2, y, value, color);
    }
}
