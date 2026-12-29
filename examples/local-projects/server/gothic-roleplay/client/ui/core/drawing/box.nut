// A drawn rectangle with a texture. It touches the game only when something changes.
class UiBox {
    view = null;
    shown = false;
    file = null;
    x = null;
    y = null;
    w = null;
    h = null;
    tint = null;
    part = null;

    constructor(texture) {
        file = texture;
        view = Sprite(0, 0, 64, 64, texture);
        view.autoUpdateViewport = true;
        view.alphaFunc = ALPHA_FUNC_BLEND;
        view.visible = false;
    }

    function draw(nx, ny, nw, nh, rgba) {
        if (nw <= 0 || nh <= 0) {
            hide();
            return;
        }

        if (nw != w || nh != h) {
            view.setSizePx(nw, nh);
            w = nw;
            h = nh;
        }

        if (nx != x || ny != y) {
            view.setPositionPx(nx, ny);
            x = nx;
            y = ny;
        }

        if (rgba != tint) {
            view.color.set(rgba[0], rgba[1], rgba[2]);
            view.color.a = rgba[3];
            tint = rgba;
        }

        if (!shown) {
            view.visible = true;
            shown = true;
        }
    }

    function crop(u, v, width, height) {
        local wanted = [u, v, width, height];
        if (part != null && part[1] == v && part[3] == height && part[0] == u && part[2] == width) {
            return;
        }

        view.setUV(u, v, width, height);
        part = wanted;
    }

    function texture(name) {
        if (name != file) {
            view.file = name;
            file = name;
        }
    }

    function hide() {
        if (shown) {
            view.visible = false;
            shown = false;
        }
    }

    function top() {
        view.top();
    }

    function release() {
        hide();
        view = null;
    }
}
