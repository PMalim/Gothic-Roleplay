// A list that unfolds to tick many entries.
class UiMultiDropdown extends UiDropdown {
    chosen = null;

    constructor(options = null) {
        chosen = [];
        base.constructor(options);
    }

    function values() {
        local out = [];
        foreach (i in chosen) {
            out.append(uiItemValue(items[i]));
        }

        return out;
    }

    function caption() {
        local out = "";
        foreach (i in chosen) {
            out += (out == "" ? "" : ", ") + textAt(i);
        }

        return out;
    }

    function paint() {
        base.paint();
        local text = caption();

        label.draw(
            rx + uiPx(10),
            ry + (rh - uiPx(18)) / 2,
            uiEllipsis(text != "" ? text : placeholder, UiTheme.font, rw - uiPx(38)),
            text != "" ? textTint() : UiTheme.muted
        );
    }

    function toggle(index) {
        local at = chosen.find(index);
        if (at != null) {
            chosen.remove(at);
        } else {
            chosen.append(index);
            chosen.sort();
        }

        repaint();
        if (onChange != null) {
            local handler = onChange;
            handler(this, chosen);
        }
    }

    function select(index) {}

    function open() {
        if (!isEnabled() || items.len() == 0) {
            return;
        }

        Ui.openPopup(this, UiPopupChecks({
            items = items,
            rows = uiMin(rows, items.len()),
            anchorTo = this,
            onPick = function(index) {
                anchorTo.toggle(index);
                repaint();
            },
        }));

        repaint();
    }
}

class UiPopupChecks extends UiPopupList {
    frames = null;
    marks = null;

    constructor(options = null) {
        frames = [];
        marks = [];
        base.constructor(options);
    }

    function indentPx(index) {
        return uiPx(22);
    }

    function paint() {
        base.paint();
        while (frames.len() < page()) {
            frames.append(field());
            marks.append(box(UiTheme.texFill));
        }

        local size = uiPx(14);
        local inset = uiPx(4);
        local picked = anchorTo != null ? anchorTo.chosen : [];

        foreach (i, frame in frames) {
            local index = first + i;
            if (i >= page() || index >= items.len()) {
                frame.hide();
                marks[i].hide();
                continue;
            }

            local x = rx + insetPx() + uiPx(4);
            local y = ry + insetPx() + i * rowPx() + (rowPx() - size) / 2;
            frame.draw(x, y, size, size, UiTheme.field);

            if (picked.find(index) != null) {
                marks[i].draw(
                    x + inset,
                    y + inset,
                    size - 2 * inset,
                    size - 2 * inset,
                    UiTheme.accent
                );
            } else {
                marks[i].hide();
            }
        }
    }
}
