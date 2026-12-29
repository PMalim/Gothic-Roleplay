// A list that unfolds to choose one entry.
class UiDropdown extends UiElement {
    items = null;
    selected = -1;
    placeholder = "";
    rows = 8;
    onChange = null;
    back = null;
    label = null;
    arrow = null;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        items = [];
        base.constructor(options);
    }

    function prefW() {
        return uiPx(200);
    }

    function build() {
        back = field();
        label = glyphs(UiTheme.font);
        arrow = box(UiTheme.texDown);
    }

    function dropReferences() {
        base.dropReferences();
        items = [];
        selected = -1;
    }

    function textAt(index) {
        return uiItemText(items[index]);
    }

    function value() {
        return selected < 0 ? null : uiItemValue(items[selected]);
    }

    function isOpen() {
        return Ui.popup != null && Ui.popup.owner == this;
    }

    function paint() {
        local size = uiPx(14);
        local has = selected >= 0 && selected < items.len();
        back.draw(rx, ry, rw, rh, isOpen() ? UiTheme.fieldFocus : fieldTint());

        label.draw(
            rx + uiPx(10),
            ry + (rh - uiPx(18)) / 2,
            uiEllipsis(has ? textAt(selected) : placeholder, UiTheme.font, rw - uiPx(38)),
            has ? textTint() : UiTheme.muted
        );

        arrow.texture(isOpen() ? UiTheme.texUp : UiTheme.texDown);

        arrow.draw(
            rx + rw - size - uiPx(9),
            ry + (rh - size) / 2,
            size,
            size,
            isEnabled() ? (Ui.hover == this ? UiTheme.fieldHover : UiTheme.accent) : UiTheme.fieldDisabled
        );
    }

    function setItems(list) {
        if (isOpen()) {
            Ui.closePopup();
        }

        items = list;
        if (selected >= items.len()) {
            selected = -1;
        }

        repaint();
    }

    function select(index) {
        if (index == selected || index < 0 || index >= items.len()) {
            return;
        }

        selected = index;
        repaint();

        if (onChange != null) {
            local handler = onChange;
            handler(this, index);
        }
    }

    function selectValue(wanted) {
        foreach (i, item in items) {
            if (uiItemValue(item) == wanted) {
                select(i);
                return true;
            }
        }

        return false;
    }

    function open() {
        if (!isEnabled() || items.len() == 0) {
            return;
        }

        Ui.openPopup(this, UiPopupList({
            items = items,
            selected = selected,
            rows = uiMin(rows, items.len()),
            anchorTo = weakref(),
            onPick = function(index) {
                local dropdown = anchorTo;
                Ui.closePopup();
                dropdown.select(index);
            },
        }));

        repaint();
    }

    function pressed(px, py) {
        open();
    }

    function wheel(direction) {
        if (Ui.focus != this) {
            return false;
        }

        select(selected + (direction > 0 ? -1 : 1));
        return true;
    }

    function key(code) {
        if (code == KEY_RETURN || code == KEY_NUMPADENTER || code == KEY_SPACE) {
            open();
        } else if (code == KEY_UP) {
            select(selected - 1);
        } else if (code == KEY_DOWN) {
            select(selected + 1);
        } else {
            return false;
        }

        return true;
    }

    function character(code) {
        local wanted = code.tochar().tolower();
        local list = isOpen() ? Ui.popup.content : null;
        local start = list != null ? list.over : selected;

        for (local i = 1; i <= items.len(); i++) {
            local index = (uiMax(-1, start) + i) % items.len();
            local text = textAt(index);

            if (text == "" || text.slice(0, 1).tolower() != wanted) {
                continue;
            }

            if (list != null) {
                list.point(index);
            } else {
                select(index);
            }

            return;
        }
    }
}
