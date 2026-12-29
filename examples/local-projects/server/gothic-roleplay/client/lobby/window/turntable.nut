// Turns the character with the mouse.
class LobbyTurntable extends UiElement {
    hint = null;
    _from = 0;

    constructor(options = null) {
        interactive = true;
        fills = true;
        base.constructor(options);
    }

    function build() {
        hint = glyphs(UiTheme.font);
    }

    function paint() {
        local text = uiEllipsis(tr("Drag with the mouse to turn the character. The wheel zooms."), UiTheme.font, rw);
        hint.draw(rx + (rw - uiTextWidth(text, UiTheme.font)) / 2, ry + rh - uiPx(24), text, UiTheme.flatText);
    }

    function pressed(px, py) {
        _from = px;
    }

    function dragged(px, py) {
        lobbyCameraTurn((_from - px) * 360.0 / uiMax(1, rw));
        _from = px;
    }

    function wheel(direction) {
        lobbyCameraZoom(direction > 0 ? 1 : -1);
        return true;
    }
}
