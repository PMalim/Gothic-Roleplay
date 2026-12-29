// Entries wrapped into rows, and scrolling through them.
function UiLog::rows() {
    local width = room();
    if (_rows != null && _rowsWidth == width && _rowsScale == Ui.scale * zoom) {
        return _rows;
    }

    local same = _rowsWidth == width && _rowsScale == Ui.scale * zoom;
    _rows = [];
    _rowsWidth = width;
    _rowsScale = Ui.scale * zoom;

    foreach (entry in entries) {
        if (entry.rows == null || !same) {
            entry.rows = uiWrapRanges(entry.text, UiTheme.font, width, zoom);
        }

        foreach (range in entry.rows) {
            _rows.append({ entry = entry, from = range.from, to = range.to });
        }
    }

    return _rows;
}

function UiLog::lastTop() {
    return uiMax(0, rows().len() - page());
}

function UiLog::scrollTo(row) {
    top = uiClamp(row, 0, lastTop());
    sticky = top == lastTop();
    repaint();
}

function UiLog::scrollBy(count) {
    scrollTo((sticky ? lastTop() : top) + count);
}

function UiLog::toBottom() {
    sticky = true;
    repaint();
}

function UiLog::widthOf(entry, from, to) {
    return from >= to ? 0 : uiTextWidth(entry.text.slice(from, to), UiTheme.font, zoom);
}
