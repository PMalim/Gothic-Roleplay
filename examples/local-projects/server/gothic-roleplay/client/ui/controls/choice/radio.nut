// One choice of a few.
class UiRadio extends UiElement {
    items = null;
    selected = 0;
    onChange = null;
    frames = null;
    labels = null;
    mark = null;
    _over = -1;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        items = [];
        frames = [];
        labels = [];
        base.constructor(options);
    }

    function dropReferences() {
        base.dropReferences();
        items = [];
    }

    function textAt(index) {
        return uiItemText(items[index]);
    }

    function value() {
        return selected >= 0 && selected < items.len() ? uiItemValue(items[selected]) : null;
    }

    function itemW(index) {
        return uiTextWidth(textAt(index), UiTheme.font) + uiPx(42);
    }

    function prefW() {
        local out = 0;
        for (local i = 0; i < items.len(); i++) {
            out += itemW(i);
        }

        return out;
    }

    function stepPx() {
        return uiPx(24);
    }

    function inline(width) {
        return prefW() <= width;
    }

    function prefH(width) {
        return inline(width) ? stepPx() : stepPx() * items.len();
    }

    function spot(index) {
        if (!inline(rw)) {
            return { x = rx, y = ry + index * stepPx(), w = rw };
        }

        local x = rx;
        for (local i = 0; i < index; i++) {
            x += itemW(i);
        }

        return { x = x, y = ry, w = itemW(index) };
    }

    function frameTint(index) {
        if (!isEnabled()) {
            return UiTheme.fieldDisabled;
        }

        if (Ui.focus == this && index == selected) {
            return UiTheme.fieldFocus;
        }

        if (Ui.hover == this && index == _over) {
            return UiTheme.fieldHover;
        }

        return UiTheme.field;
    }

    function paint() {
        if (mark != null && frames.len() < items.len()) {
            mark.release();
            _views.remove(_views.find(mark));
            mark = null;
        }

        while (frames.len() < items.len()) {
            frames.append(field());
            labels.append(glyphs(UiTheme.font));
        }

        if (mark == null) {
            mark = box(UiTheme.texFill);
        }

        local size = uiPx(16);
        local inset = uiPx(4);
        mark.hide();

        foreach (i, frame in frames) {
            if (i >= items.len()) {
                frame.hide();
                labels[i].hide();
                continue;
            }

            local at = spot(i);
            local y = at.y + (stepPx() - size) / 2;
            frame.draw(at.x, y, size, size, frameTint(i));

            labels[i].draw(
                at.x + uiPx(23),
                at.y + uiPx(3),
                uiEllipsis(textAt(i), UiTheme.font, at.w - uiPx(23)),
                textTint(i == selected ? UiTheme.title : null)
            );

            if (i == selected) {
                mark.draw(
                    at.x + inset,
                    y + inset,
                    size - 2 * inset,
                    size - 2 * inset,
                    isEnabled() ? UiTheme.accent : UiTheme.disabled
                );
            }
        }
    }

    function at(px, py) {
        for (local i = 0; i < items.len(); i++) {
            local area = spot(i);
            if (px >= area.x && px < area.x + area.w && py >= area.y && py < area.y + stepPx()) {
                return i;
            }
        }

        return -1;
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

    function hovered(px, py) {
        local now = at(px, py);
        if (now != _over) {
            _over = now;
            repaint();
        }
    }

    function released(px, py, inside) {
        if (inside) {
            select(at(px, py));
        }
    }

    function key(code) {
        if (code == KEY_LEFT || code == KEY_UP) {
            select(selected - 1);
        } else if (code == KEY_RIGHT || code == KEY_DOWN) {
            select(selected + 1);
        } else {
            return false;
        }

        return true;
    }
}
