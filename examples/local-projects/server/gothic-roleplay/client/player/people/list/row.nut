// One person of the list: a dark tile with an edge, gold for the hero.
class PlayerListRow extends UiRow {
    own = false;
    ground = null;
    border = null;

    function build() {
        ground = box(UiTheme.texFill);
        border = outline();
    }

    function paint() {
        ground.draw(rx, ry, rw, rh, UiTheme.flatTile);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(1)), own ? UiTheme.flatPaper : UiTheme.flatEdge);
    }
}

// The portrait in its own frame. Without a portrait the frame stays empty.
class PlayerListHead extends UiElement {
    file = null;
    own = false;
    image = null;
    border = null;

    function build() {
        image = box(file != null ? file : UiTheme.texFill);
        border = outline();
    }

    function paint() {
        image.draw(rx, ry, rw, rh, file != null ? UiTheme.plain : UiTheme.flatShade);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(1)), own ? UiTheme.flatGold : UiTheme.flatPaper);
    }
}
