// A list of rows, also with columns.
class UiList extends UiElement {
    items = null;
    selected = -1;
    rows = 6;
    columns = null;
    onSelect = null;
    onActivate = null;
    first = 0;
    over = -1;
    fills = true;
    back = null;
    mark = null;
    glow = null;
    bar = null;
    cells = null;
    heads = null;
    _clickAt = 0;
    _clickRow = -1;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        items = [];
        cells = [];
        heads = [];
        base.constructor(options);
    }

    function dropReferences() {
        base.dropReferences();
        items = [];
        selected = -1;
    }

    function prefW() {
        return uiPx(200);
    }

    function rowPx() {
        return uiPx(22);
    }

    function headPx() {
        return columns != null ? uiPx(24) : 0;
    }

    function insetPx() {
        return uiPx(5);
    }

    function prefH(width) {
        return rowPx() * rows + headPx() + 2 * insetPx();
    }

    function leastH(width) {
        return uiMin(prefH(width), rowPx() * 3 + headPx() + 2 * insetPx());
    }

    function page() {
        return uiMax(1, (rh - headPx() - 2 * insetPx()) / rowPx());
    }

    function build() {
        back = frame();
        mark = box(UiTheme.texFill);
        glow = box(UiTheme.texFill);
        bar = UiScrollbar(this);
    }

    function setItems(list) {
        items = list;
        if (selected >= items.len()) {
            selected = -1;
        }

        over = -1;
        repaint();
    }

    function reveal(index) {
        if (rh <= 0) {
            return;
        }

        if (index < first) {
            first = index;
        } else if (index >= first + page()) {
            first = index - page() + 1;
        }
    }

    function select(index) {
        if (items.len() == 0) {
            return;
        }

        index = uiClamp(index, 0, items.len() - 1);
        reveal(index);
        local changed = index != selected;
        selected = index;
        repaint();

        if (changed && onSelect != null) {
            local handler = onSelect;
            handler(this, index);
        }
    }

    function value() {
        return selected < 0 ? null : uiItemValue(items[selected]);
    }

    function activate() {
        if (selected >= 0 && onActivate != null) {
            local handler = onActivate;
            handler(this, selected);
        }
    }

    function scrollTo(row) {
        first = uiClamp(row, 0, uiMax(0, items.len() - page()));
        repaint();
    }
}
