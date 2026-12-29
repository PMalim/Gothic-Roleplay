// A button.
class UiButton extends UiElement {
    text = "";
    primary = false;
    onClick = null;
    icon = "";
    back = null;
    label = null;
    image = null;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        base.constructor(options);
    }

    function prefW() {
        return text == ""
            ? uiPx(UiTheme.rowHeight + 6)
            : uiTextWidth(text, UiTheme.font) + uiPx(36) + iconPx();
    }

    function iconPx() {
        return icon == "" ? 0 : (text == "" ? uiPx(16) : uiPx(22));
    }

    function build() {
        back = field();
        label = glyphs(UiTheme.font);

        if (icon != "") {
            image = box(icon);
        }
    }

    function paint() {
        back.draw(rx, ry, rw, rh, fieldTint());
        local shownText = uiEllipsis(text, UiTheme.font, rw - uiPx(12) - iconPx());
        local left = rx + (rw - uiTextWidth(shownText, UiTheme.font) - iconPx()) / 2;

        if (image == null && icon != "") {
            image = box(icon);
        }

        if (image != null) {
            if (icon == "") {
                image.hide();
            } else {
                image.texture(icon);

                image.draw(
                    left,
                    ry + (rh - uiPx(16)) / 2,
                    uiPx(16),
                    uiPx(16),
                    isEnabled() ? UiTheme.fieldHover : UiTheme.fieldDisabled
                );
            }
        }

        label.draw(
            left + iconPx(),
            ry + (rh - uiPx(18)) / 2,
            shownText,
            textTint(primary ? UiTheme.title : null)
        );
    }

    function click() {
        if (isEnabled() && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }

    function released(px, py, inside) {
        if (inside) {
            click();
        }
    }

    function key(code) {
        if (code != KEY_RETURN && code != KEY_NUMPADENTER && code != KEY_SPACE) {
            return false;
        }

        click();
        return true;
    }
}
