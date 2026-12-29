// A picture to choose, e.g. a face. uv: the part of the picture to show; null: all of it.
class LobbyTile extends UiElement {
    file = "";
    uv = null;
    caption = "";
    active = false;
    // The colour of a picture that is neither chosen nor under the cursor; null: darker.
    calm = null;
    onClick = null;

    image = null;
    border = null;
    label = null;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function build() {
        image = box(file);
        if (uv != null) {
            image.view.setUV(uv[0], uv[1], uv[2], uv[3]);
        }

        border = outline();
        label = glyphs(UiTheme.font);
    }

    function prefH(width) {
        return width;
    }

    function paint() {
        local lit = active || Ui.hover == this;
        local foot = caption != "" ? uiPx(24) : 0;
        image.draw(rx, ry, rw, rh - foot, lit ? UiTheme.plain : (calm != null ? calm : UiTheme.lobbyDim));
        border.draw(rx, ry, rw, rh - foot, uiMax(1, uiPx(active ? 3 : 1)), lit ? UiTheme.flatLit : UiTheme.flatEdge);

        local text = uiEllipsis(caption, UiTheme.font, rw);
        label.draw(
            rx + (rw - uiTextWidth(text, UiTheme.font)) / 2,
            ry + rh - uiPx(20),
            text,
            active ? UiTheme.flatLit : UiTheme.flatText
        );
    }

    function released(px, py, inside) {
        if (inside && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}
