// A list over the other windows, e.g. of a dropdown.
class UiPopupList extends UiList {
    anchorTo = null;
    onPick = null;
    atX = 0;
    atY = 0;
    menuW = 0;
    typing = false;

    constructor(options = null) {
        base.constructor(options);
        anchorTo = uiWeak(anchorTo);
        over = selected;

        if (selected >= rows) {
            first = selected - rows / 2;
        }
    }

    function arrangePopup() {
        local width = anchorTo != null ? anchorTo.rw : uiPx(menuW);
        local height = uiMin(prefH(width), Ui.height);
        local x = anchorTo != null ? anchorTo.rx : atX;
        local y = anchorTo != null ? anchorTo.ry + anchorTo.rh : atY;

        if (y + height > Ui.height) {
            y = uiMax(0, (anchorTo != null ? anchorTo.ry : atY) - height);
        }

        place(uiClamp(x, 0, uiMax(0, Ui.width - width)), y, width, height);
    }

    function paint() {
        base.paint();
        back.draw(rx, ry, rw, rh, UiTheme.line);

        if (over >= first && over < uiMin(items.len(), first + page())) {
            glow.draw(
                rx + insetPx(),
                ry + insetPx() + (over - first) * rowPx(),
                rw - 2 * insetPx() - (items.len() > page() ? uiPx(UiTheme.scrollbar + 4) : 0),
                rowPx(),
                UiTheme.select
            );
        } else {
            glow.hide();
        }
    }

    function point(index) {
        over = uiClamp(index, 0, items.len() - 1);
        reveal(over);
        repaint();
    }

    function hovered(px, py) {
        local row = rowAt(px, py);
        if (row >= 0 && row != over) {
            over = row;
            repaint();
        }
    }

    function pressed(px, py) {
        if (bar.grab(px, py)) {
            scrollTo(bar.at(py));
        }
    }

    function released(px, py, inside) {
        if (bar._grab >= 0) {
            bar._grab = -1;
            repaint();
            return;
        }

        local row = inside ? rowAt(px, py) : -1;
        if (row >= 0) {
            onPick(row);
        }
    }

    function key(code) {
        if (typing && (code == KEY_SPACE || code == KEY_HOME || code == KEY_END)) {
            return false;
        }

        if (code == KEY_UP) {
            point(over - 1);
        } else if (code == KEY_DOWN) {
            point(over + 1);
        } else if (code == KEY_PRIOR) {
            point(over - page());
        } else if (code == KEY_NEXT) {
            point(over + page());
        } else if (code == KEY_HOME) {
            point(0);
        } else if (code == KEY_END) {
            point(items.len() - 1);
        } else if (code == KEY_RETURN || code == KEY_NUMPADENTER || code == KEY_SPACE) {
            if (over >= 0) {
                onPick(over);
            }
        } else {
            return false;
        }

        return true;
    }
}
