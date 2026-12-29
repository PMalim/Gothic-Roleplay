// One community or person on the page of relations.
class MenuRelationRow extends UiElement {
    name = "";
    about = "";
    score = 0;
    attitude = "neutral";

    title = null;
    subtitle = null;
    state = null;
    track = null;
    bar = null;
    middle = null;

    function prefH(width) {
        return uiPx(44);
    }

    function prefW() {
        return uiPx(300);
    }

    function build() {
        title = glyphs(UiTheme.font);
        subtitle = glyphs(UiTheme.font);
        state = glyphs(UiTheme.font);
        track = box(UiTheme.texFill);
        bar = box(UiTheme.texFill);
        middle = box(UiTheme.texFill);
    }

    function paint() {
        local font = UiTheme.font;
        local shownAttitude = menuAttitude(attitude);
        local stateText = shownAttitude.title + "  " + (score > 0 ? "+" : "") + score;
        local stateWidth = uiTextWidth(stateText, font);
        local room = rw - stateWidth - uiPx(16);
        local shownName = uiEllipsis(name, font, room);
        local nameWidth = uiTextWidth(shownName, font);

        title.draw(rx, ry + uiPx(4), shownName, UiTheme.flatValue);
        subtitle.draw(
            rx + nameWidth + uiPx(10),
            ry + uiPx(4),
            uiEllipsis(about, font, uiMax(0, room - nameWidth - uiPx(10))),
            UiTheme.flatDim
        );
        state.draw(rx + rw - stateWidth, ry + uiPx(4), stateText, UiTheme.flatText);
        paintBar(shownAttitude.color);
    }

    function paintBar(color) {
        local y = ry + uiPx(30);
        local height = uiMax(2, uiPx(5));
        local half = rw / 2;
        local length = half * uiMin(100, abs(score)) / 100;

        track.draw(rx, y, rw, height, UiTheme.flatTile);
        bar.draw(score < 0 ? rx + half - length : rx + half, y, length, height, color);
        middle.draw(rx + half, y - uiPx(2), uiMax(1, uiPx(1)), height + 2 * uiPx(2), UiTheme.flatLine);
    }
}
