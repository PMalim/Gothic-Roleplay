// The list of topics to choose from.
DialogueRowHeight <- 24;

class DialogueChoices extends DialogueBox {
    options = null;
    locked = null;
    selected = 0;
    first = 0;
    rows = null;

    function build() {
        base.build();
        rows = [];
    }

    function prefH(width) {
        return uiPx(20) + options.len() * uiPx(DialogueRowHeight);
    }

    function capacity() {
        return uiMax(1, (rh - uiPx(20)) / uiPx(DialogueRowHeight));
    }

    function paint() {
        paintBox();
        local fits = capacity();
        first = uiClamp(first, uiMax(0, selected - fits + 1), selected);

        while (rows.len() < fits) {
            rows.append(glyphs(UiTheme.font));
        }

        foreach (i, row in rows) {
            local index = first + i;
            if (i >= fits || index >= options.len()) {
                row.hide();
                continue;
            }

            row.draw(
                rx + uiPx(20),
                ry + uiPx(10) + i * uiPx(DialogueRowHeight) + uiPx(3),
                uiEllipsis(options[index], UiTheme.font, rw - uiPx(40)),
                colorOf(index)
            );
        }
    }

    function isLocked(index) {
        return locked != null && index < locked.len() && locked[index];
    }

    function colorOf(index) {
        if (isLocked(index)) {
            return DialogueColors.locked;
        }

        return index == selected ? DialogueColors.chosen : DialogueColors.option;
    }

    function optionAt(px, py) {
        if (!contains(px, py)) {
            return null;
        }

        local row = (py - ry - uiPx(10)) / uiPx(DialogueRowHeight);
        local index = first + row;
        local isRow = py >= ry + uiPx(10) && row < capacity() && index < options.len();
        return isRow ? index : null;
    }

    function select(index) {
        if (index != selected) {
            selected = index;
            repaint();
        }
    }
}
