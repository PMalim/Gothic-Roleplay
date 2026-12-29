// A log of coloured texts that can be selected and copied.
class UiLog extends UiElement {
    limit = 200;
    quiet = false;
    visibleRows = 8;
    zoom = 1.0;
    fadeTime = 0;
    onSelect = null;

    entries = null;
    top = 0;
    sticky = true;
    start = null;
    finish = null;

    scrollbar = null;
    marks = null;
    heads = null;
    bodies = null;
    _nextId = 1;
    _rows = null;
    _rowsWidth = 0;
    _rowsScale = 0.0;
    _clickAt = 0;
    _clicks = 0;
    _clicked = null;
    _holdAt = 0;
    _fadeEnd = null;

    constructor(options = null) {
        interactive = true;
        entries = [];
        marks = [];
        heads = [];
        bodies = [];
        base.constructor(options);
    }

    function linePx() {
        return uiMax(1, uiPx(UiTheme.lineHeight * zoom));
    }

    function prefH(width) {
        return visibleRows * linePx();
    }

    function leastH(width) {
        return 2 * linePx();
    }

    function page() {
        return uiMax(1, rh / linePx());
    }

    function room() {
        return uiMax(1, rw - uiPx(UiTheme.scrollbar + 8));
    }

    function build() {
        scrollbar = UiScrollbar(this);
    }

    function append(text, color, head = "", headColor = null) {
        local now = getTickCount();
        if (fadeTime > 0) {
            _fadeEnd = now + fadeTime;
        }

        entries.append({
            id = _nextId++,
            text = head + text,
            cut = head.len(),
            color = color,
            headColor = headColor != null ? headColor : color,
            rows = null,
            bornAt = now,
        });

        _rows = null;
        while (entries.len() > limit) {
            local gone = entries.remove(0);
            if (gone.rows != null) {
                top = uiMax(0, top - gone.rows.len());
            }
        }

        if (start != null && finish.id < entries[0].id && start.id < entries[0].id) {
            deselect();
        }

        repaint();
    }

    function wipe() {
        entries.clear();
        _rows = null;
        top = 0;
        sticky = true;
        deselect();
        repaint();
    }
}
