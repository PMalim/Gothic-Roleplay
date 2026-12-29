// An item of the game on a flat tile.
class UiFlatItem extends UiItem {
    badge = "";
    solid = false;
    plain = false;
    border = null;
    badgeFill = null;
    badgeBorder = null;
    badgeLabel = null;

    function build() {
        slot = box(UiTheme.texFill);
        border = outline();
        item = UiItemView();
        _views.append(item);
        label = glyphs(UiTheme.font);
        badgeFill = box(UiTheme.texFill);
        badgeBorder = outline();
        badgeLabel = glyphs(UiTheme.font);
        stamp = box(UiTheme.texFlame);
    }

    function paint() {
        local hovered = Ui.hover == this && instance != "";
        local thick = uiMax(1, uiPx(selected ? 3 : 2));
        local tint = selected
            ? UiTheme.flatLit
            : (hovered ? UiTheme.flatLine : (instance == "" ? UiTheme.tileEmptyEdge : UiTheme.flatEdge));

        if (plain) {
            item.draw(rx, ry, rw, rh, instance, false);
            return;
        }

        slot.draw(rx, ry, rw, rh, groundTint());
        border.draw(rx, ry, rw, rh, thick, tint);

        local inset = rw / 12;
        item.draw(
            rx + inset,
            ry + inset,
            rw - 2 * inset,
            rh - 2 * inset,
            instance,
            hovered || selected
        );

        local count = amount > 1 ? "x" + amount : "";

        label.draw(
            rx + rw - uiTextWidth(count, UiTheme.font) - uiPx(7),
            ry + rh - uiPx(23),
            count,
            UiTheme.flatText
        );

        if (marked) {
            stamp.draw(rx + uiPx(3), ry + uiPx(4), uiPx(18), uiPx(18), UiTheme.flatFlame);
        } else {
            stamp.hide();
        }

        paintBadge();
    }

    function groundTint() {
        if (selected) {
            return UiTheme.flatChosen;
        }

        if (solid) {
            return UiTheme.flatShade;
        }

        return instance == "" ? UiTheme.tileEmpty : UiTheme.flatTile;
    }

    function paintBadge() {
        if (badge == "") {
            badgeFill.hide();
            badgeBorder.hide();
            badgeLabel.hide();
            return;
        }

        local width = uiTextWidth(badge, UiTheme.font) + uiPx(12);
        local height = uiPx(20);
        local x = rx + rw - width - uiPx(4);
        local y = ry + uiPx(4);

        badgeFill.draw(x, y, width, height, UiTheme.flatBadge);
        badgeBorder.draw(x, y, width, height, uiMax(1, uiPx(1)), UiTheme.flatTitle);
        badgeLabel.draw(x + uiPx(6), y + uiPx(1), badge, UiTheme.flatLit);
    }
}
