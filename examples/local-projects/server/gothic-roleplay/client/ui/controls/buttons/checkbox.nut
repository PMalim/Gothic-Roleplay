// A box to tick, with a text.
class UiCheckbox extends UiElement {
    text = "";
    checked = false;
    group = "";
    onChange = null;
    frame = null;
    mark = null;
    label = null;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        base.constructor(options);
    }

    function prefW() {
        return uiTextWidth(text, UiTheme.font) + uiPx(30);
    }

    function prefH(width) {
        return uiPx(24);
    }

    function build() {
        frame = field();
        mark = box(UiTheme.texFill);
        label = glyphs(UiTheme.font);
    }

    function paint() {
        local size = uiPx(18);
        local y = ry + (rh - size) / 2;
        local inset = uiPx(5);
        frame.draw(rx, y, size, size, fieldTint());

        if (checked) {
            mark.draw(
                rx + inset,
                y + inset,
                size - 2 * inset,
                size - 2 * inset,
                isEnabled() ? UiTheme.accent : UiTheme.disabled
            );
        } else {
            mark.hide();
        }

        label.draw(
            rx + uiPx(27),
            ry + (rh - uiPx(18)) / 2,
            uiEllipsis(text, UiTheme.font, rw - uiPx(27)),
            textTint()
        );
    }

    function setChecked(on) {
        if (checked == on) {
            return;
        }

        checked = on;
        if (on && group != "" && parent != null) {
            foreach (other in parent.children) {
                if (
                    other != this
                    && other instanceof UiCheckbox
                    && other.group == group
                    && other.checked
                ) {
                    other.checked = false;
                    other.repaint();
                }
            }
        }

        repaint();
        if (onChange != null) {
            local handler = onChange;
            handler(this, checked);
        }
    }

    function toggle() {
        if (isEnabled() && !(group != "" && checked)) {
            setChecked(!checked);
        }
    }

    function released(px, py, inside) {
        if (inside) {
            toggle();
        }
    }

    function key(code) {
        if (code != KEY_SPACE && code != KEY_RETURN) {
            return false;
        }

        toggle();
        return true;
    }
}
