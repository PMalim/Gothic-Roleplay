// A text, also wrapped into many lines.
class UiText extends UiElement {
    text = "";
    font = null;
    color = null;
    align = "left";
    wrap = false;
    zoom = 1.0;
    shadow = false;
    lines = null;
    _linesFor = null;

    function fontName() {
        return font != null ? font : UiTheme.font;
    }

    function linePx() {
        return uiPx((fontName() == UiTheme.fontBig ? 34 : UiTheme.lineHeight) * zoom);
    }

    function prefW() {
        return uiTextWidth(text, fontName(), zoom) + 1;
    }

    function split_(width) {
        width = (width / zoom).tointeger();
        return wrap || text.find("\n") != null
            ? uiWrap(text, fontName(), width)
            : [uiEllipsis(text, fontName(), width)];
    }

    function prefH(width) {
        return linePx() * split_(width).len();
    }

    function paint() {
        local rows = split_(rw);
        local step = linePx();

        local layers = shadow ? 2 : 1;

        while (_views.len() < rows.len() * layers) {
            glyphs(fontName());
        }

        foreach (i, view in _views) {
            local row = i / layers;
            if (row >= rows.len()) {
                view.hide();
                continue;
            }

            local width = align == "left" ? 0 : uiTextWidth(rows[row], fontName(), zoom);

            local x = align == "center"
                ? rx + (rw - width) / 2
                : (align == "right" ? rx + rw - width : rx);

            local dark = shadow && i % 2 == 0;
            local away = dark ? uiMax(1, uiPx(1)) : 0;
            view.draw(x + away, ry + row * step + away, rows[row], dark ? UiTheme.textShadow : textTint(color), zoom);
        }
    }
}
