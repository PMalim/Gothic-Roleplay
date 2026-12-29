// Choosing a key.
UiKeyNames <- { byCode = {} };

function uiKeyName(code) {
    if (code < 0) {
        return tr("none");
    }

    if (UiKeyNames.byCode.len() == 0) {
        local constants = [getroottable(), getconsttable()];
        foreach (widths in constants) {
            foreach (name, value in widths) {
                if (
                    typeof name == "string"
                    && typeof value == "integer"
                    && name.len() > 4
                    && name.slice(0, 4) == "KEY_"
                    && name.find("KEY_DELAY") == null
                ) {
                    UiKeyNames.byCode[value] <- name.slice(4);
                }
            }
        }
    }

    return code in UiKeyNames.byCode ? UiKeyNames.byCode[code] : "#" + code;
}

class UiKeyBind extends UiElement {
    value = -1;
    onChange = null;
    back = null;
    label = null;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        base.constructor(options);
    }

    function prefW() {
        return uiPx(130);
    }

    function build() {
        back = field();
        label = glyphs(UiTheme.font);
    }

    function paint() {
        local shownText = uiEllipsis(
            wantsKeys ? tr("press a key") : uiKeyName(value),
            UiTheme.font,
            rw - uiPx(12)
        );

        back.draw(rx, ry, rw, rh, wantsKeys ? UiTheme.fieldFocus : fieldTint());

        label.draw(
            rx + (rw - uiTextWidth(shownText, UiTheme.font)) / 2,
            ry + (rh - uiPx(18)) / 2,
            shownText,
            wantsKeys ? UiTheme.title : textTint()
        );
    }

    function wait(on) {
        wantsKeys = on;
        wantsText = on;
        Ui.blockChat(on);
        repaint();
    }

    function blink(now) {}

    function setValue(code) {
        if (code == value) {
            return;
        }

        value = code;
        repaint();

        if (onChange != null) {
            local handler = onChange;
            handler(this, code);
        }
    }

    function released(px, py, inside) {
        if (inside && isEnabled()) {
            wait(!wantsKeys);
        }
    }

    function focused(on) {
        if (!on && wantsKeys) {
            wantsKeys = false;
            wantsText = false;
        }

        repaint();
    }

    function key(code) {
        if (!wantsKeys) {
            if (code != KEY_RETURN && code != KEY_SPACE) {
                return false;
            }

            wait(true);
            return true;
        }

        wait(false);
        setValue(code == KEY_BACK ? -1 : code);
        return true;
    }
}
