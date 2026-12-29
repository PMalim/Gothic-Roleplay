// The dark box shared by the subtitle and the list of topics.
DialogueColors <- {
    back = UiTheme.flatPanel,
    edge = UiTheme.flatEdge,
    speaker = UiTheme.flatTitle,
    line = [214, 206, 192, 255],
    option = UiTheme.flatText,
    chosen = UiTheme.flatLit,
    locked = UiTheme.flatDim,
};

class DialogueBox extends UiElement {
    fill = null;
    border = null;

    function build() {
        fill = box(UiTheme.texPanel);
        border = gilt();
    }

    function paintBox() {
        fill.draw(rx, ry, rw, rh, DialogueColors.back);
        border.draw(rx, ry, rw, rh);
    }
}
