// What the highlighted answer gives: a few short lines above the answers.
class PrologueNote extends DialogueBox {
    text = "";
    rows = null;

    function build() {
        base.build();
        rows = [];
    }

    function wrapped(width) {
        local lines = [];
        foreach (part in split(text, "\n")) {
            lines.extend(uiWrap(part, UiTheme.font, width - uiPx(40)));
        }

        return lines;
    }

    function prefH(width) {
        return uiPx(20) + wrapped(width).len() * uiPx(UiTheme.lineHeight);
    }

    function paint() {
        paintBox();
        local lines = wrapped(rw);
        while (rows.len() < lines.len()) {
            rows.append(glyphs(UiTheme.font));
        }

        foreach (i, row in rows) {
            if (i < lines.len()) {
                row.draw(rx + uiPx(20), ry + uiPx(10) + i * uiPx(UiTheme.lineHeight), lines[i], UiTheme.flatValue);
            } else {
                row.hide();
            }
        }
    }
}
