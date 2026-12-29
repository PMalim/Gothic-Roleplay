// One character on the list.
class LobbyCharacterRow extends UiElement {
    name = "";
    about = "";
    active = false;
    onClick = null;

    fill = null;
    border = null;
    title = null;
    subtitle = null;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function prefH(width) {
        return uiPx(56);
    }

    function build() {
        fill = box(UiTheme.texFill);
        border = outline();
        title = glyphs(UiTheme.font);
        subtitle = glyphs(UiTheme.font);
    }

    function paint() {
        local lit = active || Ui.hover == this;
        local room = rw - uiPx(24);
        fill.draw(rx, ry, rw, rh, active ? UiTheme.flatChosen : UiTheme.flatTile);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(active ? 2 : 1)), lit ? UiTheme.flatLit : UiTheme.flatEdge);
        title.draw(rx + uiPx(12), ry + uiPx(9), uiEllipsis(name, UiTheme.font, room), active ? UiTheme.flatLit : UiTheme.flatValue);
        subtitle.draw(rx + uiPx(12), ry + uiPx(30), uiEllipsis(about, UiTheme.font, room), UiTheme.flatDim);
    }

    function released(px, py, inside) {
        if (inside && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}
