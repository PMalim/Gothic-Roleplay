// Pages with tabs above them.
class UiTabs extends UiElement {
    fills = true;
    selected = 0;
    onChange = null;
    pages = null;
    backs = null;
    labels = null;
    line = null;
    _over = -1;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        pages = [];
        backs = [];
        labels = [];
        flex = 1;
        base.constructor(options);
    }

    function page(title, options = null) {
        local panel = add(UiPanel(options));
        pages.append({ title = title, panel = panel });
        return panel;
    }

    function dropReferences() {
        base.dropReferences();
        pages.clear();
    }

    function headPx() {
        return uiPx(28);
    }

    function tabW(index) {
        local total = 0;
        foreach (page in pages) {
            total += uiTextWidth(page.title, UiTheme.font) + uiPx(28);
        }

        local own = uiTextWidth(pages[index].title, UiTheme.font) + uiPx(28);
        return total > rw ? own * rw / total : own;
    }

    function leastH(width) {
        return uiMin(prefH(width), headPx() + uiPx(100));
    }

    function focusChildren() {
        return selected < pages.len() ? [pages[selected].panel] : [];
    }

    function prefW() {
        local out = 0;
        foreach (page in pages) {
            out = uiMax(out, page.panel.prefW());
        }

        return out;
    }

    function prefH(width) {
        local out = 0;
        foreach (page in pages) {
            out = uiMax(out, page.panel.prefH(width));
        }

        return out + headPx() + uiPx(10);
    }

    function build() {
        line = box(UiTheme.texFill);
    }

    function layout() {
        foreach (i, page in pages) {
            if (i != selected) {
                page.panel.conceal();
            }
        }

        if (selected < pages.len()) {
            pages[selected].panel.place(rx, ry + headPx() + uiPx(10), rw, rh - headPx() - uiPx(10));
        }
    }

    function tabTint(index) {
        if (index == selected) {
            return Ui.focus == this ? UiTheme.fieldFocus : UiTheme.fieldHover;
        }

        return index == _over && Ui.hover == this ? UiTheme.field : UiTheme.fieldPressed;
    }

    function paint() {
        while (backs.len() < pages.len()) {
            backs.append(field());
            labels.append(glyphs(UiTheme.font));
        }

        local x = rx;
        foreach (i, page in pages) {
            local width = tabW(i);
            backs[i].draw(x, ry, width - uiPx(2), headPx(), tabTint(i));

            labels[i].draw(
                x + uiPx(13),
                ry + uiPx(5),
                uiEllipsis(page.title, UiTheme.font, width - uiPx(18)),
                i == selected ? UiTheme.title : UiTheme.muted
            );

            x += width;
        }

        line.draw(rx, ry + headPx() + uiPx(1), rw, uiMax(1, uiPx(1)), UiTheme.line);
    }

    function tabAt(px, py) {
        if (py >= ry + headPx()) {
            return -1;
        }

        local x = rx;
        foreach (i, page in pages) {
            x += tabW(i);
            if (px < x) {
                return i;
            }
        }

        return -1;
    }

    function hit(px, py) {
        local found = base.hit(px, py);
        return found == this && tabAt(px, py) < 0 ? null : found;
    }

    function select(index) {
        if (index == selected || index < 0 || index >= pages.len()) {
            return;
        }

        selected = index;
        Ui.invalidate();

        if (onChange != null) {
            local handler = onChange;
            handler(this, index);
        }
    }

    function hovered(px, py) {
        _over = tabAt(px, py);
        repaint();
    }

    function pressed(px, py) {
        select(tabAt(px, py));
    }

    function key(code) {
        if (code == KEY_LEFT) {
            select(selected - 1);
        } else if (code == KEY_RIGHT) {
            select(selected + 1);
        } else {
            return false;
        }

        return true;
    }
}
