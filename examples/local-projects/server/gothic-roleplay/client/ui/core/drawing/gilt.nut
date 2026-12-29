// The frame of a window: a dark edge, a thin gold line inside it and stronger gold corners.
class UiGilt {
    edge = null;
    line = null;
    corners = null;
    shown = false;

    constructor() {
        edge = UiOutline();
        line = UiOutline();
        corners = [];
        for (local i = 0; i < 8; i++) {
            corners.append(UiBox(UiTheme.texFill));
        }
    }

    function draw(x, y, w, h, lineTint = null, cornerTint = null) {
        local thin = uiMax(1, uiPx(1));
        local inset = uiPx(4);
        edge.draw(x, y, w, h, thin, UiTheme.giltEdge);
        line.draw(x + inset, y + inset, w - 2 * inset, h - 2 * inset, thin, lineTint != null ? lineTint : UiTheme.giltLine);
        drawCorners(x + inset, y + inset, w - 2 * inset, h - 2 * inset, cornerTint != null ? cornerTint : UiTheme.flatGold);
        shown = true;
    }

    function drawCorners(x, y, w, h, tint) {
        local long = uiPx(18);
        local thick = uiMax(2, uiPx(2));

        foreach (i, place in [[x, y], [x + w, y], [x, y + h], [x + w, y + h]]) {
            local right = i % 2;
            local low = i / 2;
            corners[i * 2].draw(place[0] - right * long, place[1] - low * thick, long, thick, tint);
            corners[i * 2 + 1].draw(place[0] - right * thick, place[1] - low * long, thick, long, tint);
        }
    }

    function each(action) {
        action(edge);
        action(line);
        foreach (corner in corners) {
            action(corner);
        }
    }

    function hide() {
        if (shown) {
            each(@(part) part.hide());
            shown = false;
        }
    }

    function top() {
        each(@(part) part.top());
    }

    function release() {
        each(@(part) part.release());
        corners.clear();
        shown = false;
    }
}
