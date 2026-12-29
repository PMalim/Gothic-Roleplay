// Small signs of what a bonus gives.
PlayerBonusPartIcon <- 13;
PlayerBonusPartSpace <- 9;
PlayerBonusPartZoom <- 0.8;

class PlayerBonusParts extends UiElement {
    parts = null;
    icons = null;
    texts = null;

    function build() {
        icons = [];
        texts = [];
        foreach (part in parts) {
            icons.append([box(part.icon), box(part.icon)]);
            texts.append([glyphs(UiTheme.font), glyphs(UiTheme.font)]);
        }
    }

    function linePx() {
        return uiPx(UiTheme.lineHeight * PlayerBonusPartZoom);
    }

    function partWidth(part) {
        return uiPx(PlayerBonusPartIcon + 4) + uiTextWidth(part.value, UiTheme.font, PlayerBonusPartZoom);
    }

    function lines(width) {
        local rows = [];
        local used = 0;
        foreach (index, part in parts) {
            local wide = partWidth(part);
            if (rows.len() == 0 || used + uiPx(PlayerBonusPartSpace) + wide > width) {
                rows.append({ items = [], width = 0 });
                used = 0;
            }

            local row = rows[rows.len() - 1];
            used += (row.items.len() > 0 ? uiPx(PlayerBonusPartSpace) : 0) + wide;
            row.items.append(index);
            row.width = used;
        }

        return rows;
    }

    function prefH(width) {
        return linePx() * lines(width).len();
    }

    function paint() {
        foreach (number, row in lines(rw)) {
            local x = rx + rw - row.width;
            local y = ry + number * linePx();
            foreach (index in row.items) {
                paintPart(index, x, y);
                x += partWidth(parts[index]) + uiPx(PlayerBonusPartSpace);
            }
        }
    }

    function paintPart(index, x, y) {
        local part = parts[index];
        local side = uiPx(PlayerBonusPartIcon);
        local top = y + (linePx() - side) / 2;
        local away = uiMax(1, uiPx(1));
        local color = part.good ? UiTheme.flatValue : PlayerBonusHarmful;
        local textX = x + side + uiPx(4);

        icons[index][0].draw(x + away, top + away, side, side, UiTheme.textShadow);
        icons[index][1].draw(x, top, side, side, color);
        texts[index][0].draw(textX + away, y + away, part.value, UiTheme.textShadow, PlayerBonusPartZoom);
        texts[index][1].draw(textX, y, part.value, color, PlayerBonusPartZoom);
    }
}
