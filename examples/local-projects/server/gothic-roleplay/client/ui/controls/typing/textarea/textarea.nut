// A field for many lines of text.
class UiTextArea extends UiInput {
    fills = true;
    rows = 4;
    scrollbar = null;
    labels = null;
    marks = null;
    top = 0;
    _rows = null;
    _rowsFor = null;
    _rowsWidth = 0;

    constructor(options = null) {
        maxLength = 1000;
        labels = [];
        marks = [];
        base.constructor(options);
    }

    function linePx() {
        return uiPx(UiTheme.lineHeight);
    }

    function prefH(width) {
        return rows * linePx() + uiPx(14);
    }

    function leastH(width) {
        return uiMin(rows, 2) * linePx() + uiPx(14);
    }

    function sidePx() {
        return uiPx(UiTheme.scrollbar);
    }

    function page() {
        return uiMax(1, (rh - uiPx(14)) / linePx());
    }

    function build() {
        back = frame();
        mark = null;
        bar = box(UiTheme.texFill);
        scrollbar = UiScrollbar(this);
    }

    function segments() {
        local width = room();
        if (_rows != null && _rowsFor == text && _rowsWidth == width) {
            return _rows;
        }

        local out = uiWrapRanges(text, UiTheme.font, width);
        _rows = out;
        _rowsFor = text;
        _rowsWidth = width;
        return out;
    }

    function rowOf(position) {
        local all = segments();
        for (local i = all.len() - 1; i > 0; i--) {
            if (all[i].from <= position) {
                return i;
            }
        }

        return 0;
    }

    function follow() {
        if (rw <= 0) {
            return;
        }

        local row = rowOf(caret);
        if (row < top) {
            top = row;
        } else if (row >= top + page()) {
            top = row - page() + 1;
        }
    }

    function scrollTo(row) {
        top = uiClamp(row, 0, uiMax(0, segments().len() - page()));
        repaint();
    }
}
