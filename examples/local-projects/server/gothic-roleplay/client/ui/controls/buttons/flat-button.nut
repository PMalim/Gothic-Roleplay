// A button without decorations, for the windows of the gamemode.
class UiFlatButton extends UiElement {
    text = "";
    icon = "";
    active = false;
    solid = false;
    onClick = null;
    fill = null;
    border = null;
    label = null;
    image = null;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function prefW() {
        return text == "" ? uiPx(44) : uiTextWidth(text, UiTheme.font) + uiPx(24);
    }

    function build() {
        fill = box(UiTheme.texFill);
        border = outline();
        label = glyphs(UiTheme.font);

        if (icon != "") {
            image = box(icon);
        }
    }

    function isLit() {
        return active || (Ui.hover == this && isEnabled());
    }

    function inkTint() {
        if (!isEnabled()) {
            return UiTheme.flatOff;
        }

        if (active) {
            return image != null ? UiTheme.flatInk : UiTheme.flatLit;
        }

        if (Ui.hover == this) {
            return UiTheme.flatLit;
        }

        return image != null ? UiTheme.flatDim : UiTheme.flatText;
    }

    function paint() {
        local thick = uiMax(1, uiPx(isLit() ? 2 : 1));
        local ink = inkTint();

        fill.draw(
            rx,
            ry,
            rw,
            rh,
            active && image != null ? UiTheme.flatPaper : (solid ? UiTheme.flatShade : UiTheme.flatTile)
        );

        border.draw(rx, ry, rw, rh, thick, isLit() ? UiTheme.flatLit : UiTheme.flatEdge);

        if (image != null) {
            local size = uiMin(rw, rh) * 7 / 10;
            image.draw(rx + (rw - size) / 2, ry + (rh - size) / 2, size, size, ink);
        }

        local shownText = uiEllipsis(text, UiTheme.font, rw - uiPx(4));

        label.draw(
            rx + (rw - uiTextWidth(shownText, UiTheme.font)) / 2,
            ry + (rh - uiPx(18)) / 2,
            shownText,
            ink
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
}
