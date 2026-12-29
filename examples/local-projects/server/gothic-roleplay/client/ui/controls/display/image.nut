// A picture.
class UiImage extends UiElement {
    file = "";
    color = null;
    uv = null;
    aspect = 0.0;
    onClick = null;
    image = null;

    constructor(options = null) {
        base.constructor(options);
        interactive = onClick != null;
    }

    function prefW() {
        return uiPx(64);
    }

    function prefH(width) {
        return aspect > 0 ? (width / aspect).tointeger() : uiPx(64);
    }

    function build() {
        image = box(file);
        if (uv != null) {
            image.view.setUV(uv[0], uv[1], uv[2], uv[3]);
        }
    }

    function paint() {
        image.texture(file);
        image.draw(rx, ry, rw, rh, color != null ? color : UiTheme.plain);
    }

    function released(px, py, inside) {
        if (inside && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}
