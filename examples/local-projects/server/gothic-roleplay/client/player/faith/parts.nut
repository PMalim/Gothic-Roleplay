// The ground of the window in the colours of the god.
class ShrineCard extends UiCard {
    look = null;

    function paint() {
        fill.draw(rx, ry, rw, rh, look.ground);
        border.draw(rx, ry, rw, rh, look.edge, look.bright);
    }
}

// The sign of the god. Its light grows and fades during a prayer.
class ShrineSign extends UiElement {
    look = null;
    power = 0.25;
    halo = null;
    sign = null;

    function build() {
        halo = box(UiTheme.texHalo);
        sign = box(look.sign);
    }

    function paint() {
        local color = [look.glow[0], look.glow[1], look.glow[2], (255 * power).tointeger()];
        local spread = rw / 3;
        halo.draw(rx - spread, ry - spread, rw + 2 * spread, rh + 2 * spread, color);
        sign.draw(rx, ry, rw, rh, look.bright);
    }
}

// Faith as a bar, with a mark where every gift waits.
class ShrineBar extends UiElement {
    look = null;
    value = 0;
    max = 100;
    marks = null;
    track = null;
    fill = null;
    border = null;
    lines = null;

    function build() {
        track = box(UiTheme.texFill);
        fill = box(UiTheme.texFill);
        lines = [];
        foreach (mark in marks) {
            lines.append(box(UiTheme.texFill));
        }

        border = outline();
    }

    function paint() {
        local thick = uiMax(1, uiPx(1));
        track.draw(rx, ry, rw, rh, UiTheme.flatShade);
        fill.draw(rx, ry, (rw * uiClamp(value / max.tofloat(), 0.0, 1.0)).tointeger(), rh, look.fill);
        foreach (i, mark in marks) {
            local at = (rw * uiClamp(mark / max.tofloat(), 0.0, 1.0)).tointeger();
            lines[i].draw(rx + uiMin(at, rw - thick), ry, thick, rh, value >= mark ? look.bright : UiTheme.flatLine);
        }

        border.draw(rx, ry, rw, rh, thick, look.edge);
    }
}

// One gift: bright when the faith is strong enough.
class ShrineGift extends UiRow {
    look = null;
    owned = false;
    ground = null;
    border = null;

    function build() {
        ground = box(UiTheme.texFill);
        border = outline();
    }

    function paint() {
        ground.draw(rx, ry, rw, rh, UiTheme.flatTile);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(1)), owned ? look.edge : UiTheme.flatEdge);
    }
}
