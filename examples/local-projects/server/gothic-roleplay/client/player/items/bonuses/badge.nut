// One active bonus on the screen: the picture and its time.
PlayerBonusBadgeSize <- 40;
PlayerBonusItemZoom <- 1.3;

class PlayerBonusBadge extends UiElement {
    instance = "";
    file = "";
    harmful = false;
    slot = null;
    border = null;
    item = null;
    icon = null;

    function build() {
        slot = box(UiTheme.texFill);
        border = outline();
        icon = box(file);
        item = UiItemView();
        _views.append(item);
    }

    function prefW() {
        return uiPx(PlayerBonusBadgeSize);
    }

    function prefH(width) {
        return width;
    }

    function paint() {
        slot.draw(rx, ry, rw, rw, UiTheme.flatShade);
        border.draw(rx, ry, rw, rw, uiMax(1, uiPx(1.5)), harmful ? PlayerBonusHarmful : UiTheme.flatLine);

        if (instance == "") {
            item.hide();
            drawIcon();
        } else {
            icon.hide();
            drawItem();
        }
    }

    function drawItem() {
        local side = (rw * PlayerBonusItemZoom + 0.5).tointeger();
        local away = (rw - side) / 2;
        item.draw(rx + away, ry + away, side, side, instance, true);
    }

    function drawIcon() {
        local side = (rw * 0.55 + 0.5).tointeger();
        local away = (rw - side) / 2;
        icon.draw(rx + away, ry + away, side, side, harmful ? PlayerBonusHarmful : UiTheme.flatTitle);
    }
}
