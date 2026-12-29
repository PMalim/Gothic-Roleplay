// One tab of a row of tabs: a name, lit from below when it is chosen.
class UiFlatTab extends UiElement {
    text = "";
    active = false;
    onClick = null;

    fill = null;
    ground = null;
    light = null;
    label = null;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function prefW() {
        return uiTextWidth(text, UiTheme.font) + uiPx(24);
    }

    function prefH(width) {
        return uiPx(36);
    }

    function build() {
        fill = box(UiTheme.texFill);
        ground = box(UiTheme.texFill);
        light = box(UiTheme.texFill);
        label = glyphs(UiTheme.font);
    }

    function paint() {
        local lit = active || Ui.hover == this;
        local thin = uiMax(1, uiPx(1));
        local thick = uiMax(2, uiPx(2));
        if (lit && !active) {
            fill.draw(rx, ry, rw, rh - thin, UiTheme.hover);
        } else {
            fill.hide();
        }

        ground.draw(rx, ry + rh - thin, rw, thin, UiTheme.flatEdge);

        if (active) {
            light.draw(rx, ry + rh - thick, rw, thick, UiTheme.flatFlame);
        } else {
            light.hide();
        }

        local shown = uiEllipsis(text, UiTheme.font, rw - uiPx(8));
        local x = rx + (rw - uiTextWidth(shown, UiTheme.font)) / 2;
        label.draw(x, ry + (rh - uiPx(18)) / 2, shown, lit ? UiTheme.flatLit : UiTheme.flatText);
    }

    function released(px, py, inside) {
        if (inside && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}
