// The bar of scrolling.
class UiScrollbar {
    track = null;
    thumb = null;
    x = 0;
    y = 0;
    w = 0;
    h = 0;
    total = 0;
    page = 0;
    first = 0;
    _grab = -1;

    constructor(owner) {
        track = owner.box(UiTheme.texFill);
        thumb = owner.box(UiTheme.texFill);
    }

    function hide() {
        track.hide();
        thumb.hide();
    }

    function contains(px, py) {
        return px >= x - uiPx(4) && px < x + w && py >= y && py < y + h;
    }

    function needed() {
        return total > page;
    }

    function thumbH() {
        return uiMax(uiPx(20), h * page / uiMax(1, total));
    }

    function thumbY() {
        return y + (h - thumbH()) * first / uiMax(1, total - page);
    }

    function draw(nx, ny, nw, nh, all, visibleRows, firstRow) {
        x = nx;
        y = ny;
        w = nw;
        h = nh;
        total = all;
        page = visibleRows;
        first = firstRow;

        if (!needed()) {
            hide();
            return;
        }

        track.draw(x, y, w, h, UiTheme.hover);
        thumb.draw(x, thumbY(), w, thumbH(), _grab >= 0 ? UiTheme.title : UiTheme.accent);
    }

    function grab(px, py) {
        if (!needed() || px < x - uiPx(4)) {
            return false;
        }

        _grab = py >= thumbY() && py < thumbY() + thumbH() ? py - thumbY() : thumbH() / 2;
        return true;
    }

    function at(py) {
        local span = h - thumbH();

        return span <= 0
            ? 0
            : uiClamp(
                ((py - _grab - y) * (total - page) / span.tofloat() + 0.5).tointeger(),
                0,
                uiMax(0, total - page)
            );
    }
}
