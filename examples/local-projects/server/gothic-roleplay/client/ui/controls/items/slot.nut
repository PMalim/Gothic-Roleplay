// A place for an item, with the number of its key.
class UiSlot extends UiFlatItem {
    number = "";
    numberLabel = null;

    function build() {
        base.build();
        numberLabel = glyphs(UiTheme.font);
    }

    function paint() {
        base.paint();
        numberLabel.draw(
            rx + uiPx(5),
            ry + uiPx(2),
            number,
            instance == "" ? UiTheme.flatDim : UiTheme.flatValue,
            0.85
        );
    }
}
